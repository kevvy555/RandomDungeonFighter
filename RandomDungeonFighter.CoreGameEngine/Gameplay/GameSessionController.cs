using System;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GameSessionController
{
    private readonly MultiplayerManager _multiplayer;
    private int _activeMapLayer;
    private int _playerLayer;
    private double _zSliceZ = double.NaN;

    public GameSession Session { get; }
    public SegmentWorld World { get; private set; }

    /// <summary>
    /// The spatial manager for this session. Null when using the legacy (non-spatial) path.
    /// </summary>
    public SpatialManager? Spatial { get; }

    public int PlayerLayer => _playerLayer;
    public bool IsPlaying { get; set; } = true;
    public float SpeedTilesPerSecond { get; set; } = 6f;
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;

    public GameSessionController(GameSession session, MultiplayerManager multiplayer)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        _multiplayer = multiplayer ?? throw new ArgumentNullException(nameof(multiplayer));
        World = session.World;
        Spatial = session.Spatial;
        LoadNeighborMaps();
    }

    public void SetCollisionRadius(float radiusTiles)
    {
        World.Player.CollisionRadius = radiusTiles;
    }

    public void Update(InputState input, float deltaSeconds)
    {
        if (!IsPlaying)
            return;

        UpdateActiveLayerMap();
        UpdateFacing(input);

        var prevSegment = World.Player.Position.Segment;
        CharacterMovement.Step(World, input, SpeedTilesPerSecond, deltaSeconds);

        // Detect boundary crossing after movement
        if (Spatial is not null)
            DetectAndHandleBoundaryCrossing(prevSegment);

        // Automatically transition Z level when walking into the sphere boundary
        if (Spatial is not null)
            TryAutoZTransition(input);

        if (Spatial is not null)
            _multiplayer.UpdateLocalPlayer(World.Player.Position);
        else
            _multiplayer.UpdateLocalPlayer(World.Player.X, World.Player.Y);
    }

    /// <summary>
    /// Detects if the player has moved outside the current segment bounds
    /// and performs coordinate wrapping + segment swap if needed.
    /// </summary>
    private void DetectAndHandleBoundaryCrossing(SegmentAddress previousSegment)
    {
        var size = Session.Config.SegmentSizeTiles;
        var px = World.Player.X;
        var py = World.Player.Y;
        var seg = World.Player.Position.Segment;

        long dsx = 0, dsy = 0;
        if (px < 0) dsx = -1;
        else if (px >= size) dsx = 1;
        if (py < 0) dsy = -1;
        else if (py >= size) dsy = 1;

        if (dsx == 0 && dsy == 0)
        {
            CheckSegmentTransition(previousSegment);
            return;
        }

        var newSegAddr = seg.Offset(dsx, dsy, 0);
        var wrappedX = px - (dsx * size);
        var wrappedY = py - (dsy * size);

        DebugLog.Log($"[BOUNDARY] Crossing from {seg} to {newSegAddr} (wrapped: {wrappedX:F2}, {wrappedY:F2})");

        PerformSegmentSwap(newSegAddr, wrappedX, wrappedY, previousSegment);
    }

    /// <summary>
    /// After movement, checks whether the player has crossed a segment boundary
    /// and notifies the <see cref="SpatialManager"/> if so (v4 req 8, 9).
    /// </summary>
    private void CheckSegmentTransition(SegmentAddress previousSegment)
    {
        if (Spatial is null)
            return;

        var currentSegment = World.Player.Position.Segment;
        if (currentSegment == previousSegment)
            return;

        Spatial.NotifyEntitySegmentChanged(previousSegment, currentSegment);
        Spatial.ActivateSegment(currentSegment);
        Spatial.SuspendSegment(previousSegment);
        Spatial.PreloadNeighbours(currentSegment);
    }

    /// <summary>
    /// Performs a full segment swap: loads new segment content, wraps the player position,
    /// updates the session and world state, and loads neighbor maps for the new segment.
    /// </summary>
    private void PerformSegmentSwap(SegmentAddress newSegment, float wrappedX, float wrappedY, SegmentAddress previousSegment)
    {
        if (Spatial is null)
            return;

        // Ensure the target segment is generated and active
        Spatial.ActivateSegment(newSegment);

        var segment = Spatial.GetOrCreateSegment(newSegment);
        if (segment.Content is not SegmentContent newContent)
        {
            DebugLog.Log($"[BOUNDARY] Target segment {newSegment} has no dungeon content, blocking crossing");
            // Revert player position to clamp within current segment
            var size = Session.Config.SegmentSizeTiles;
            World.Player.X = Math.Clamp(World.Player.X, 0.5f, size - 0.5f);
            World.Player.Y = Math.Clamp(World.Player.Y, 0.5f, size - 0.5f);
            return;
        }

        // Preserve collision radius
        var collisionRadius = World.Player.CollisionRadius;

        // Swap session data to new segment
        Session.SwapActiveSegment(newContent);
        World = newContent.World;
        World.Player.CollisionRadius = collisionRadius;

        // Update player position in the new world: new segment + wrapped local coords
        World.Player.Position = new SpatialCoordinate(
            newSegment,
            new LocalPosition(wrappedX, wrappedY, World.Player.Position.Local.Z));

        // Reset layer tracking for the new segment
        _activeMapLayer = 0;
        _playerLayer = 0;

        // Notify spatial engine of the segment change
        Spatial.NotifyEntitySegmentChanged(previousSegment, newSegment);
        Spatial.SuspendSegment(previousSegment);
        Spatial.PreloadNeighbours(newSegment);

        // Load neighbor density maps for edge collision
        LoadNeighborMaps();

        // Reapply Z-slice so the sphere cross-section stays correct
        if (!double.IsNaN(_zSliceZ))
            ApplyZSlice();

        DebugLog.Log($"[BOUNDARY] Segment swap complete: now in {newSegment}");
    }

    /// <summary>
    /// Loads density maps from neighbor segments into the world for edge collision.
    /// Only loads from segments that exist and have dungeon content.
    /// </summary>
    private void LoadNeighborMaps()
    {
        if (Spatial is null)
            return;

        World.ClearNeighborMaps();

        var currentSeg = World.Player.Position.Segment;
        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        ];

        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = Spatial.TryGetSegment(neighborAddr);

            if (neighborSeg?.Content is SegmentContent neighborContent)
            {
                World.SetNeighborMap(dx, dy, neighborContent.Map);
            }
        }
    }

    public bool TryChangePlayerLayer(int delta)
    {
        var map = World.Map;
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
            return false;

        var target = Math.Clamp(_playerLayer + delta, 0, Session.TotalLayers - 1);
        if (target == _playerLayer)
            return false;

        var exposed = Session.ExposedLayerDepth[y][x];
        if (delta > 0 && target > exposed)
            return false;

        if (delta < 0)
        {
            if (!TryGetOrCreateLayerTile(x, y, target, out var targetTile) || !targetTile.IsWalkable)
                return false;
        }

        _playerLayer = target;
        SetActiveLayer(_playerLayer);
        EnsurePlayerTileWalkable(x, y, _playerLayer);
        return true;
    }

    /// <summary>
    /// Current absolute Z position in segment-coordinate space.
    /// Returns <see cref="double.NaN"/> if not yet initialised (non-spatial mode).
    /// </summary>
    public double ZSlice => _zSliceZ;

    /// <summary>
    /// Moves the player's Z viewing slice by one tile-height increment (up = negative, down = positive).
    /// Recomputes the density map from the sphere equation at the new Z height so the visible
    /// circle shrinks/grows smoothly. Performs a segment swap when crossing a segment boundary.
    /// </summary>
    public bool TryChangeZLevel(int delta)
    {
        if (Spatial is null || delta == 0)
            return false;

        EnsureZSliceInitialized();

        var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
        var newZ = _zSliceZ + (delta * tileStep);

        // Find the sphere shape from the region stack
        var sphere = FindSphereShape();
        if (sphere is null)
            return false;

        // Check if the player's current tile would be inside the sphere at the new Z
        var px = (int)MathF.Floor(World.Player.X);
        var py = (int)MathF.Floor(World.Player.Y);
        if (!IsTileInsideSphere(sphere, World.Player.Position.Segment, px, py, newZ))
        {
            DebugLog.Log($"[Z-MOVE] Player tile ({px},{py}) would be outside sphere at Z={newZ:F3}, blocking");
            return false;
        }

        var currentSeg = World.Player.Position.Segment;
        var currentSegZ = currentSeg.SegZ;
        var newSegZ = (long)Math.Floor(newZ);

        // Check if we crossed a segment boundary in Z
        if (newSegZ != currentSegZ)
        {
            var newSegAddr = currentSeg.Offset(0, 0, newSegZ - currentSegZ);

            Spatial.ActivateSegment(newSegAddr);
            var segment = Spatial.GetOrCreateSegment(newSegAddr);
            if (segment.Content is not SegmentContent newContent)
            {
                DebugLog.Log($"[Z-MOVE] Target segment {newSegAddr} has no content, blocking Z change");
                return false;
            }

            var previousSeg = currentSeg;
            var collisionRadius = World.Player.CollisionRadius;
            var playerX = World.Player.X;
            var playerY = World.Player.Y;

            Session.SwapActiveSegment(newContent);
            World = newContent.World;
            World.Player.CollisionRadius = collisionRadius;
            World.Player.Position = new SpatialCoordinate(
                newSegAddr,
                new LocalPosition(playerX, playerY, World.Player.Position.Local.Z));

            _activeMapLayer = 0;
            _playerLayer = 0;

            Spatial.NotifyEntitySegmentChanged(previousSeg, newSegAddr);
            Spatial.SuspendSegment(previousSeg);
            Spatial.PreloadNeighbours(newSegAddr);
            LoadNeighborMaps();

            DebugLog.Log($"[Z-MOVE] Segment swap from Z={previousSeg.SegZ} to Z={newSegAddr.SegZ}");
        }

        _zSliceZ = newZ;
        ApplyZSlice();

        DebugLog.Log($"[Z-MOVE] Z slice now {_zSliceZ:F3}");
        return true;
    }

    /// <summary>
    /// Recomputes the density map of the current (and neighbor) segments to match the
    /// current <see cref="_zSliceZ"/>, then rebuilds the distance field for collision.
    /// </summary>
    private void ApplyZSlice()
    {
        var sphere = FindSphereShape();
        if (sphere is null)
            return;

        ApplyZSliceToMap(sphere, World.Player.Position.Segment, World.Map);
        World.RebuildDistanceField();

        // Also recompute neighbor maps so edge collision stays correct
        if (Spatial is null)
            return;

        World.ClearNeighborMaps();
        var currentSeg = World.Player.Position.Segment;
        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        ];

        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = Spatial.TryGetSegment(neighborAddr);
            if (neighborSeg?.Content is not SegmentContent neighborContent)
                continue;

            ApplyZSliceToMap(sphere, neighborAddr, neighborContent.Map);
            World.SetNeighborMap(dx, dy, neighborContent.Map);
        }
    }

    /// <summary>
    /// Overwrites a density map based on the sphere cross-section at the current Z slice.
    /// Tiles inside the sphere at this Z become floor (-1), tiles outside become wall (+1).
    /// </summary>
    private void ApplyZSliceToMap(SphereRegionShape sphere, SegmentAddress segAddr, DensityMap map)
    {
        var size = map.Width;
        var tileSize = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;
        var dz = _zSliceZ - sphere.CenterZ;
        var xyRadiusSq = radiusSq - (dz * dz);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var tileWorldX = segAddr.SegX + (x + 0.5) * tileSize;
            var tileWorldY = segAddr.SegY + (y + 0.5) * tileSize;
            var dx = tileWorldX - sphere.CenterX;
            var dy = tileWorldY - sphere.CenterY;

            map.At(x, y) = (dx * dx + dy * dy) <= xyRadiusSq ? -1f : 1f;
        }
    }

    private bool IsTileInsideSphere(SphereRegionShape sphere, SegmentAddress seg, int tileX, int tileY, double z)
    {
        var tileSize = 1.0 / Session.Config.SegmentSizeTiles;
        var worldX = seg.SegX + (tileX + 0.5) * tileSize;
        var worldY = seg.SegY + (tileY + 0.5) * tileSize;
        var dx = worldX - sphere.CenterX;
        var dy = worldY - sphere.CenterY;
        var dz = z - sphere.CenterZ;
        return (dx * dx + dy * dy + dz * dz) <= (sphere.Radius * sphere.Radius);
    }

    /// <summary>
    /// Finds the <see cref="SphereRegionShape"/> from the region stack for the current segment.
    /// Returns null if not in a sphere region or not using spatial mode.
    /// </summary>
    public SphereRegionShape? FindSphereShape()
    {
        if (Spatial is null)
            return null;

        var regions = Spatial.ResolveRegions(World.Player.Position.Segment);
        foreach (var region in regions)
        {
            if (region.Shape is SphereRegionShape sphere)
                return sphere;
        }

        return null;
    }

    /// <summary>
    /// After movement, checks if the player is pushing against the sphere boundary.
    /// If the tile ahead would be walkable at an adjacent Z level, automatically
    /// transitions the Z slice so the player can walk onto the sphere surface.
    /// </summary>
    private bool TryAutoZTransition(InputState input)
    {
        if (double.IsNaN(_zSliceZ))
            return false;

        // Need directional input
        var dx = 0f;
        var dy = 0f;
        if (input.Left) dx -= 1;
        if (input.Right) dx += 1;
        if (input.Up) dy -= 1;
        if (input.Down) dy += 1;
        if (dx == 0 && dy == 0)
            return false;

        var len = MathF.Sqrt(dx * dx + dy * dy);
        dx /= len;
        dy /= len;

        // Probe slightly ahead of the player in the movement direction
        var probeDistance = World.Player.CollisionRadius + 0.15f;
        var probeX = World.Player.X + dx * probeDistance;
        var probeY = World.Player.Y + dy * probeDistance;

        // If the probe point is already walkable, no transition needed
        if (World.IsWalkable(probeX, probeY))
            return false;

        // The probe hit a wall. Check if it's a sphere boundary that opens up at an adjacent Z.
        var sphere = FindSphereShape();
        if (sphere is null)
            return false;

        var tileStep = 1.0 / Session.Config.SegmentSizeTiles;
        var seg = World.Player.Position.Segment;
        var probeTileX = (int)MathF.Floor(probeX);
        var probeTileY = (int)MathF.Floor(probeY);
        var currentTileX = (int)MathF.Floor(World.Player.X);
        var currentTileY = (int)MathF.Floor(World.Player.Y);

        // Try both Z directions, prefer toward sphere centre (equator)
        ReadOnlySpan<int> zDeltas = _zSliceZ >= sphere.CenterZ ? [-1, 1] : [1, -1];

        foreach (var zd in zDeltas)
        {
            var candidateZ = _zSliceZ + (zd * tileStep);

            // Target tile must be inside sphere at new Z
            if (!IsTileInsideSphere(sphere, seg, probeTileX, probeTileY, candidateZ))
                continue;

            // Player's current tile must remain inside at new Z
            if (!IsTileInsideSphere(sphere, seg, currentTileX, currentTileY, candidateZ))
                continue;

            return TryChangeZLevel(zd);
        }

        return false;
    }

    private void EnsureZSliceInitialized()
    {
        if (!double.IsNaN(_zSliceZ) || Spatial is null)
            return;

        _zSliceZ = World.Player.Position.Segment.SegZ + 0.5;
    }

    private void UpdateActiveLayerMap()
    {
        var map = World.Map;
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
            return;

        if (_playerLayer == _activeMapLayer)
            return;

        SetActiveLayer(_playerLayer);
        EnsurePlayerTileWalkable(x, y, _playerLayer);
    }

    private void SetActiveLayer(int layer)
    {
        Session.ApplyLayerToPrimaryMap(layer);
        _activeMapLayer = layer;
        World.RebuildDistanceField();
        DebugLog.Log($"[LAYER] Active collision layer set to {layer}");
    }

    private void EnsurePlayerTileWalkable(int x, int y, int layerDepth)
    {
        if (!TryGetOrCreateLayerTile(x, y, layerDepth, out var tile))
            return;

        if (tile.IsWalkable)
            return;

        tile.TileType = TileType.Floor;
        tile.ObjectType = "BrokenRock";
        tile.IsWalkable = true;
        tile.Durability = 0f;
        tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

        Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);

        var currentLevelMap = Session.LevelMaps[layerDepth];
        var currentTileMap = Session.LevelTileMaps[layerDepth];
        if (currentLevelMap is not null && currentTileMap is not null)
        {
            currentTileMap.Tiles[y][x] = TileType.Floor;
            currentLevelMap.At(x, y) = -1f;
        }

        World.RebuildDistanceField();
    }

    public bool TryAttack(float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        var (tx, ty) = GetFacingTile();
        return TryAttackAt(tx, ty, damage);
    }

    public bool TryAttackAt(int tx, int ty, float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        var currentLayerDepth = _playerLayer;
        if (!TryGetOrCreateLayerTile(tx, ty, currentLayerDepth, out var tile))
            return false;

        if (!tile.IsDestructible)
            return false;

        // Floor tiles can only be destroyed if adjacent to the player
        if (tile.ObjectType == "Floor")
        {
            var playerX = (int)MathF.Floor(World.Player.X);
            var playerY = (int)MathF.Floor(World.Player.Y);

            // Check if tile is adjacent (within 1 tile in any direction, including diagonals)
            var distX = MathF.Abs(tx - playerX);
            var distY = MathF.Abs(ty - playerY);

            if (distX > 1 || distY > 1)
            {
                DebugLog.Log($"Floor tile at ({tx},{ty}) too far from player at ({playerX},{playerY})", DebugLogSeverity.Warning);
                return false; // Too far away
            }
        }

        tile.Durability -= damage;
        DebugLog.Log($"Tile hit at ({tx},{ty}) layer {currentLayerDepth} type {tile.ObjectType} durability {tile.Durability}/{tile.MaxDurability}");

        var currentLevelMap = Session.LevelMaps[currentLayerDepth];
        var currentTileMap = Session.LevelTileMaps[currentLayerDepth];
        var exposedDepth = Session.ExposedLayerDepth[ty][tx];

        if (tile.Durability <= 0)
        {
            if (tile.ObjectType == "Wall" && Session.IsMapLayer(currentLayerDepth))
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "BrokenRock";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                DebugLog.Log($"[LAYER] Rock broken at ({tx},{ty}) layer {currentLayerDepth}");
                return true;
            }

            // If we're already on the bottom layer, convert this tile to a floor so the bottom texture shows.
            if (currentLayerDepth >= Session.TotalLayers - 1)
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "Floor";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                DebugLog.Log($"[LAYER EXPOSURE] Bottom layer floor revealed at ({tx},{ty}) using texture {Session.GetLayerTileVariantName(currentLayerDepth)}");
                return true;
            }

            if (currentLayerDepth != exposedDepth)
            {
                tile.TileType = TileType.Floor;
                tile.ObjectType = "Floor";
                tile.IsWalkable = true;
                tile.Durability = 0f;
                tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);

                if (currentLayerDepth == _activeMapLayer)
                    Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
                if (currentLevelMap is not null && currentTileMap is not null)
                {
                    currentTileMap.Tiles[ty][tx] = TileType.Floor;
                    currentLevelMap.At(tx, ty) = -1f;
                }

                if (currentLayerDepth == _activeMapLayer)
                    World.RebuildDistanceField();
                return true;
            }

            // Remove tile and expose next layer
            if (currentLayerDepth == _activeMapLayer)
                Session.TileLayer.RemoveTile(tx, ty, currentLayerDepth, Session.TileMap, Session.Map);
            if (currentLevelMap is not null && currentTileMap is not null)
            {
                currentTileMap.Tiles[ty][tx] = TileType.Floor;
                currentLevelMap.At(tx, ty) = -1f;
            }
            if (currentLayerDepth == _activeMapLayer)
                World.RebuildDistanceField();

            // Try to load next layer if available
            TryExposeNextLayer(tx, ty);
        }
        else
        {
            if (currentLayerDepth == _activeMapLayer)
                Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
            if (currentLevelMap is not null && currentTileMap is not null)
            {
                currentTileMap.Tiles[ty][tx] = tile.TileType;
                currentLevelMap.At(tx, ty) = tile.TileType == TileType.Floor ? -1f : 1f;
            }
        }

        return true;
    }

    private bool TryGetOrCreateLayerTile(int x, int y, int layerDepth, out Tile tile)
    {
        if (Session.TileLayer.TryGetTile(x, y, layerDepth, out tile))
            return true;

        if (!Session.GeneratedLayers[layerDepth])
            Session.GenerateLayer(layerDepth);

        var map = Session.LevelMaps[layerDepth];
        var tileMap = Session.LevelTileMaps[layerDepth];
        if (map is null || tileMap is null)
        {
            tile = null!;
            return false;
        }

        var isWall = map.Sample(x, y) > 0f;
        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        var tileVariant = Session.GetLayerTileVariant(layerDepth);

        tile = new Tile
        {
            GridX = x,
            GridY = y,
            LayerDepth = layerDepth,
            TileVariant = tileVariant,
            TileType = isWall ? TileType.Wall : TileType.Floor,
            IsWalkable = !isWall,
            IsDestructible = true,
            Durability = isWall ? defaultWallDurability : defaultFloorDurability,
            MaxDurability = isWall ? defaultWallDurability : defaultFloorDurability,
            ObjectType = isWall ? "Wall" : "Floor"
        };

        if (layerDepth == _activeMapLayer)
            Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
        Session.TileLayer.ApplyTile(tile, tileMap, map);
        return true;
    }

    /// <summary>
    /// When a tile is destroyed, decrement the exposed layer and instantiate the next layer's tile if it exists.
    /// </summary>
    private void TryExposeNextLayer(int x, int y)
    {
        var currentLayerDepth = Session.ExposedLayerDepth[y][x];
        var nextLayerDepth = currentLayerDepth + 1;

        // No more layers below
        if (nextLayerDepth >= Session.TotalLayers)
        {
            var currentVariantName = Session.GetLayerTileVariantName(currentLayerDepth);
            DebugLog.Log($"[LAYER EXPOSURE] Reached bottom! No more layers below layer {currentLayerDepth}. Total layers: {Session.TotalLayers}. Texture: {currentVariantName}");
            return;
        }

        DebugLog.Log($"[LAYER EXPOSURE] Starting exposure at ({x},{y})");
        DebugLog.Log($"[LAYER EXPOSURE] Current exposed layer: {currentLayerDepth}, Next layer: {nextLayerDepth}, TotalLayers: {Session.TotalLayers}");

        // Generate the next layer if not yet generated (lazy loading)
        if (!Session.GeneratedLayers[nextLayerDepth])
        {
            DebugLog.Log($"[LAYER EXPOSURE] Next layer not generated yet, generating...");
            Session.GenerateLayer(nextLayerDepth);
        }
        else
        {
            DebugLog.Log($"[LAYER EXPOSURE] Next layer already generated");
        }

        var isBottomLayer = nextLayerDepth >= (Session.TotalLayers - 1);
        DebugLog.Log($"[LAYER EXPOSURE] Is bottom layer after exposure: {isBottomLayer}");

        // Decrement exposed layer
        var oldExposed = Session.ExposedLayerDepth[y][x];
        Session.ExposedLayerDepth[y][x] = nextLayerDepth;
        DebugLog.Log($"[LAYER EXPOSURE] Updated ExposedLayerDepth[{y}][{x}] from {oldExposed} to {nextLayerDepth}");

        // Instantiate tile from next layer
        var nextLevelMap = Session.LevelMaps[nextLayerDepth];
        var nextTileMap = Session.LevelTileMaps[nextLayerDepth];
        var updateActive = nextLayerDepth == _activeMapLayer;

        DebugLog.Log($"[LAYER EXPOSURE] Looking at maps for layer {nextLayerDepth}");

        var isMapLayer = Session.IsMapLayer(nextLayerDepth);
        var isWall = isMapLayer && nextLevelMap.Sample(x, y) > 0f;
        nextTileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

        DebugLog.Log($"[LAYER EXPOSURE] Tile type at ({x},{y}) in layer {nextLayerDepth}: {(isWall ? "WALL" : "FLOOR")}");

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;

        // Use the layer's consistent tile variant
        int tileVariant = Session.GetLayerTileVariant(nextLayerDepth);
        var tileVariantName = Session.GetLayerTileVariantName(nextLayerDepth);
        DebugLog.Log($"[LAYER EXPOSURE] Assigned variant {tileVariant} ({tileVariantName}) to layer {nextLayerDepth}");

        var tile = new Tile
        {
            GridX = x,
            GridY = y,
            LayerDepth = nextLayerDepth,
            TileVariant = tileVariant,
            TileType = isWall ? TileType.Wall : TileType.Floor,
            IsWalkable = !isWall,
            IsDestructible = true,
            Durability = isWall ? defaultWallDurability : defaultFloorDurability,
            MaxDurability = isWall ? defaultWallDurability : defaultFloorDurability,
            ObjectType = isWall ? "Wall" : "Floor"
        };

        if (updateActive)
            Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
        Session.TileLayer.ApplyTile(tile, nextTileMap, nextLevelMap);
        DebugLog.Log($"[LAYER EXPOSURE] Created {(isWall ? "WALL" : "FLOOR")} tile at ({x},{y}) layer {nextLayerDepth}");

        DebugLog.Log("[LAYER EXPOSURE] Rebuilding distance field");
        if (updateActive)
            World.RebuildDistanceField();
        DebugLog.Log($"[LAYER EXPOSURE] Completed layer exposure at ({x},{y})");
    }

    public (int X, int Y) GetFacingTile()
    {
        var x = (int)MathF.Floor(World.Player.X);
        var y = (int)MathF.Floor(World.Player.Y);

        return Facing switch
        {
            FacingDirection.Up => (x, y - 1),
            FacingDirection.Down => (x, y + 1),
            FacingDirection.Left => (x - 1, y),
            FacingDirection.Right => (x + 1, y),
            _ => (x, y)
        };
    }

    private void UpdateFacing(InputState input)
    {
        if (input.Up)
            Facing = FacingDirection.Up;
        else if (input.Down)
            Facing = FacingDirection.Down;
        else if (input.Left)
            Facing = FacingDirection.Left;
        else if (input.Right)
            Facing = FacingDirection.Right;
    }
}
