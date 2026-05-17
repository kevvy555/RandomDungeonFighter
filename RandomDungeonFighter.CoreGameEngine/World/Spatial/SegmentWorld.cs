using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// Result of entity collision resolution applied after wall collision passes.
/// </summary>
public delegate PlayerCollisionResult? EntityCollisionResolver(
    float newX, float newY, float prevX, float prevY, float collisionRadius);

public sealed class SegmentWorld
{
    public DensityMap Map { get; private set; }

    /// <summary>
    /// The player's simulation entity — owns position and collision radius.
    /// Typed as <see cref="WorldEntity"/> so any world-space entity can fill this role.
    /// </summary>
    public WorldEntity Player { get; }

    private float[] _distanceToWall;

    /// <summary>
    /// Optional entity collision resolver callback. When set, called after wall collision
    /// to resolve player↔monster and player↔corpse collisions.
    /// </summary>
    public EntityCollisionResolver? EntityCollisionCallback { get; set; }

    /// <summary>
    /// Speed multiplier from the last entity collision resolution (1.0 = normal).
    /// Read by the movement system to slow the player on corpses.
    /// </summary>
    public float LastCollisionSpeedMultiplier { get; private set; } = 1f;

    /// <summary>
    /// Scale multiplier from the last entity collision resolution (1.0 = normal).
    /// Read by the rendering system to enlarge the player sprite on corpses.
    /// </summary>
    public float LastCollisionScaleMultiplier { get; private set; } = 1f;

    /// <summary>
    /// Neighbor density maps keyed by (dx, dy) offset (-1, 0, or 1).
    /// Used for cross-segment collision sampling at edges.
    /// </summary>
    private readonly Dictionary<(int dx, int dy), DensityMap> _neighborMaps = new();

    public SegmentWorld(DensityMap map, WorldEntity player)
    {
        Map = map;
        Player = player ?? throw new ArgumentNullException(nameof(player));

        _distanceToWall = BuildDistanceField(map);
    }

    /// <summary>
    /// Replaces the current density map and rebuilds the distance field.
    /// </summary>
    public void SwapMap(DensityMap newMap)
    {
        ArgumentNullException.ThrowIfNull(newMap);
        Map = newMap;
        _distanceToWall = BuildDistanceField(Map);
    }

    /// <summary>
    /// Sets a neighbor density map for cross-segment edge collision.
    /// </summary>
    public void SetNeighborMap(int dx, int dy, DensityMap map)
    {
        _neighborMaps[(dx, dy)] = map;
    }

    /// <summary>
    /// Removes all neighbor density maps.
    /// </summary>
    public void ClearNeighborMaps()
    {
        _neighborMaps.Clear();
    }

    public void RebuildDistanceField()
    {
        _distanceToWall = BuildDistanceField(Map);
    }

    public float GetDistanceToWall(float x, float y)
    {
        return SampleDistanceToWall(x, y);
    }

    public bool IsWalkable(float x, float y)
    {
        // Reject wall tiles immediately — the bilinear distance field is
        // continuous across floor/wall boundaries and can report high distance
        // values even inside wall tiles (especially when approaching from
        // the floor side going north or west).  This prevents clipping.
        var tileX = (int)MathF.Floor(x);
        var tileY = (int)MathF.Floor(y);

        // Check if the tile is within the current segment or a neighbor
        if (!IsTileFloor(tileX, tileY))
            return false;

        var dist = SampleDistanceToWall(x, y);
        if (dist > Player.CollisionRadius)
            return true;

        // The bilinear distance field underestimates at floor tiles surrounded
        // by walls on multiple sides (dead ends, stair bottoms, sphere-edge
        // entrances) because neighbouring wall tiles contribute 0 to the blend.
        // Fall back to a tile-bounds check: enforce a per-edge margin of 0.5
        // toward any neighbouring wall (matching sprite half-width) and a
        // small margin toward open neighbours so the player stays centered.
        var tx = x - tileX;
        var ty = y - tileY;

        // Check each edge: if the neighbor tile is a wall, keep 0.5 (sprite
        // half-width) from that edge; otherwise use a small default margin.
        const float wallMargin = 0.5f;   // sprite half-width — no visual overlap
        const float openMargin = 0.05f;  // stay slightly inside the tile

        bool wallLeft  = !IsTileFloor(tileX - 1, tileY);
        bool wallRight = !IsTileFloor(tileX + 1, tileY);
        bool wallUp    = !IsTileFloor(tileX, tileY - 1);
        bool wallDown  = !IsTileFloor(tileX, tileY + 1);

        float marginLeft  = wallLeft  ? wallMargin : openMargin;
        float marginRight = wallRight ? wallMargin : openMargin;
        float marginUp    = wallUp    ? wallMargin : openMargin;
        float marginDown  = wallDown  ? wallMargin : openMargin;

        return tx >= marginLeft  && tx <= 1f - marginRight
            && ty >= marginUp    && ty <= 1f - marginDown;
    }

    /// <summary>
    /// Checks if a tile is a floor (non-wall) tile, supporting both local
    /// coordinates and cross-segment neighbor lookups.
    /// </summary>
    private bool IsTileFloor(int tileX, int tileY)
    {
        // In-bounds: check local map
        if (tileX >= 0 && tileX < Map.Width && tileY >= 0 && tileY < Map.Height)
            return Map.Sample(tileX, tileY) <= 0;

        // Out-of-bounds: check neighbor segment maps
        int dx = 0, dy = 0;
        var nx = tileX;
        var ny = tileY;

        if (tileX < 0) { dx = -1; nx = tileX + Map.Width; }
        else if (tileX >= Map.Width) { dx = 1; nx = tileX - Map.Width; }

        if (tileY < 0) { dy = -1; ny = tileY + Map.Height; }
        else if (tileY >= Map.Height) { dy = 1; ny = tileY - Map.Height; }

        if (_neighborMaps.TryGetValue((dx, dy), out var neighborMap))
        {
            if (nx >= 0 && nx < neighborMap.Width && ny >= 0 && ny < neighborMap.Height)
                return neighborMap.Sample(nx, ny) <= 0;
        }

        return false; // No neighbor data — treat as wall
    }

    /// <summary>
    /// Returns whether the integer tile <paramref name="tileX"/>, <paramref name="tileY"/> is walkable
    /// floor for density purposes (including cross-segment neighbors), matching the delegate passed to
    /// <see cref="WeaponWorldObbBuilder.IsWeaponClear"/> from <see cref="TryMoveWithWeapon"/>.
    /// Does not apply distance-field or player-margin rules from <see cref="IsWalkable"/>.
    /// </summary>
    public bool IsFloorTile(int tileX, int tileY) => IsTileFloor(tileX, tileY);

    /// <summary>
    /// Returns <c>true</c> if all <paramref name="weaponObbs"/> are clear of wall tiles
    /// at the player's current position. Used to validate a rotation before committing it.
    /// </summary>
    public bool IsWeaponObbsClear(IReadOnlyList<PartRelativeObb> weaponObbs)
    {
        if (weaponObbs.Count == 0) return true;
        return WeaponWorldObbBuilder.IsWeaponClear(Player.X, Player.Y, weaponObbs, IsTileFloor);
    }

    public bool TryMove(float dx, float dy)
    {
        if (dx == 0 && dy == 0)
            return false;

        var nx = Player.X + dx;
        var ny = Player.Y + dy;

        if (!IsWalkable(nx, ny))
            return false;

        // Apply entity collision resolution (player↔monster, player↔corpse)
        if (EntityCollisionCallback is not null)
        {
            var result = EntityCollisionCallback(nx, ny, Player.X, Player.Y, Player.CollisionRadius);
            if (result.HasValue)
            {
                var r = result.Value;
                if (r.Blocked)
                {
                    LastCollisionSpeedMultiplier = 1f;
                    LastCollisionScaleMultiplier = 1f;
                    return false;
                }

                // Validate adjusted position is still walkable
                nx = r.X;
                ny = r.Y;
                if (!IsWalkable(nx, ny))
                {
                    LastCollisionSpeedMultiplier = 1f;
                    LastCollisionScaleMultiplier = 1f;
                    return false;
                }

                LastCollisionSpeedMultiplier = r.SpeedMultiplier;
                LastCollisionScaleMultiplier = r.ScaleMultiplier;
            }
        }

        Player.X = nx;
        Player.Y = ny;
        return true;
    }

    public void MoveWithSlide(float dx, float dy)
    {
        if (dx == 0 && dy == 0)
            return;

        if (TryMove(dx, dy))
            return;

        if (dx != 0)
            TryMove(dx, 0);

        if (dy != 0)
            TryMove(0, dy);
    }

    /// <summary>
    /// Like <see cref="TryMove"/> but additionally checks that every weapon part OBB
    /// remains on walkable tiles and clear of any <paramref name="obstacleObbs"/>.
    /// When <paramref name="weaponObbs"/> is empty the call is equivalent to <see cref="TryMove"/>.
    /// </summary>
    public bool TryMoveWithWeapon(
        float dx, float dy,
        IReadOnlyList<PartRelativeObb> weaponObbs,
        IReadOnlyList<WorldObb>? obstacleObbs = null)
    {
        if (dx == 0 && dy == 0)
            return false;

        var nx = Player.X + dx;
        var ny = Player.Y + dy;

        if (!IsWalkable(nx, ny))
            return false;

        if (EntityCollisionCallback is not null)
        {
            var result = EntityCollisionCallback(nx, ny, Player.X, Player.Y, Player.CollisionRadius);
            if (result.HasValue)
            {
                var r = result.Value;
                if (r.Blocked)
                {
                    LastCollisionSpeedMultiplier = 1f;
                    LastCollisionScaleMultiplier = 1f;
                    return false;
                }

                nx = r.X;
                ny = r.Y;
                if (!IsWalkable(nx, ny))
                {
                    LastCollisionSpeedMultiplier = 1f;
                    LastCollisionScaleMultiplier = 1f;
                    return false;
                }

                LastCollisionSpeedMultiplier = r.SpeedMultiplier;
                LastCollisionScaleMultiplier = r.ScaleMultiplier;
            }
        }

        if (weaponObbs.Count > 0 &&
            !WeaponWorldObbBuilder.IsWeaponClear(nx, ny, weaponObbs, IsTileFloor, obstacleObbs))
            return false;

        Player.X = nx;
        Player.Y = ny;
        return true;
    }

    /// <summary>
    /// Like <see cref="MoveWithSlide"/> but enforces weapon-part OBB clearance
    /// against tile walls and optional entity <paramref name="obstacleObbs"/>.
    /// When <paramref name="weaponObbs"/> is empty the call is equivalent to <see cref="MoveWithSlide"/>.
    /// </summary>
    public void MoveWithWeaponSlide(
        float dx, float dy,
        IReadOnlyList<PartRelativeObb> weaponObbs,
        IReadOnlyList<WorldObb>? obstacleObbs = null)
    {
        if (dx == 0 && dy == 0)
            return;

        if (TryMoveWithWeapon(dx, dy, weaponObbs, obstacleObbs))
            return;

        if (dx != 0)
            TryMoveWithWeapon(dx, 0, weaponObbs, obstacleObbs);

        if (dy != 0)
            TryMoveWithWeapon(0, dy, weaponObbs, obstacleObbs);
    }

    private float SampleDistanceToWall(float x, float y)
    {
        var w = Map.Width;
        var h = Map.Height;

        // Fully outside with no chance of neighbor data
        if (x < -1 || y < -1 || x >= w + 1 || y >= h + 1)
            return 0f;

        var x0 = (int)MathF.Floor(x);
        var y0 = (int)MathF.Floor(y);
        var x1 = x0 + 1;
        var y1 = y0 + 1;

        var tx = x - x0;
        var ty = y - y0;

        var d00 = SampleDistanceAt(x0, y0);
        var d10 = SampleDistanceAt(x1, y0);
        var d01 = SampleDistanceAt(x0, y1);
        var d11 = SampleDistanceAt(x1, y1);

        var dx0 = Lerp(d00, d10, tx);
        var dx1 = Lerp(d01, d11, tx);
        return Lerp(dx0, dx1, ty);
    }

    /// <summary>
    /// Samples the distance-to-wall at an integer coordinate.
    /// For in-bounds coordinates, reads the local distance field.
    /// For out-of-bounds coordinates, checks neighbor density maps.
    /// </summary>
    private float SampleDistanceAt(int x, int y)
    {
        var w = Map.Width;
        var h = Map.Height;

        if (x >= 0 && x < w && y >= 0 && y < h)
            return _distanceToWall[(y * w) + x];

        // Determine which neighbor direction and wrapped coordinate
        int dx = 0, dy = 0;
        var nx = x;
        var ny = y;

        if (x < 0) { dx = -1; nx = x + w; }
        else if (x >= w) { dx = 1; nx = x - w; }

        if (y < 0) { dy = -1; ny = y + h; }
        else if (y >= h) { dy = 1; ny = y - h; }

        if (_neighborMaps.TryGetValue((dx, dy), out var neighborMap))
        {
            if (nx >= 0 && nx < neighborMap.Width && ny >= 0 && ny < neighborMap.Height)
            {
                var isWall = neighborMap.Sample(nx, ny) > 0;
                return isWall ? 0f : 2f;
            }
        }

        return 0f;
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + ((b - a) * t);
    }

    private static float[] BuildDistanceField(DensityMap map)
    {
        var width = map.Width;
        var height = map.Height;
        var dist = new float[width * height];

        var pq = new PriorityQueue<(int X, int Y), float>();

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var idx = (y * width) + x;
            if (map.Sample(x, y) > 0)
            {
                dist[idx] = 0f;
                pq.Enqueue((x, y), 0f);
            }
            else
            {
                dist[idx] = float.PositiveInfinity;
            }
        }

        var neighborOffsets = new (int dx, int dy, float cost)[]
        {
            (1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f),
            (1, 1, 1.4142135f), (1, -1, 1.4142135f), (-1, 1, 1.4142135f), (-1, -1, 1.4142135f)
        };

        while (pq.TryDequeue(out var current, out var currentDist))
        {
            var idx = (current.Y * width) + current.X;
            if (currentDist > dist[idx])
                continue;

            foreach (var (dx, dy, cost) in neighborOffsets)
            {
                var nx = current.X + dx;
                var ny = current.Y + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    continue;

                var nIdx = (ny * width) + nx;
                var nd = currentDist + cost;
                if (nd < dist[nIdx])
                {
                    dist[nIdx] = nd;
                    pq.Enqueue((nx, ny), nd);
                }
            }
        }

        // Cap remaining infinity to a finite max so bilinear Lerp
        // doesn't produce NaN (infinity - infinity = NaN).
        const float maxDist = 1000f;
        for (var i = 0; i < dist.Length; i++)
        {
            if (float.IsPositiveInfinity(dist[i]))
                dist[i] = maxDist;
        }

        return dist;
    }
}
