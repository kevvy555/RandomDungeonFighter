using System;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GameSessionController
{
    private readonly MultiplayerManager _multiplayer;
    private int _activeMapLayer;
    private int _playerLayer;

    public DungeonSession Session { get; }
    public DungeonWorld World { get; private set; }

    /// <summary>
    /// The spatial manager for this session. Null when using the legacy (non-spatial) path.
    /// </summary>
    public SpatialManager? Spatial { get; }

    public int PlayerLayer => _playerLayer;
    public bool IsPlaying { get; set; } = true;
    public float SpeedTilesPerSecond { get; set; } = 6f;
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;

    public GameSessionController(DungeonSession session, MultiplayerManager multiplayer)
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

    public void Update(DungeonInputState input, float deltaSeconds)
    {
        if (!IsPlaying)
            return;

        UpdateActiveLayerMap();
        UpdateFacing(input);

        var prevSegment = World.Player.Position.Segment;
        DungeonMovement.Step(World, input, SpeedTilesPerSecond, deltaSeconds);

        // Detect boundary crossing after movement
        if (Spatial is not null)
            DetectAndHandleBoundaryCrossing(prevSegment);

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
        if (segment.Content is not DungeonSegmentContent newContent)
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

            if (neighborSeg?.Content is DungeonSegmentContent neighborContent)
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

    private bool TryGetOrCreateLayerTile(int x, int y, int layerDepth, out DungeonTile tile)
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

        tile = new DungeonTile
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

        var tile = new DungeonTile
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

    private void UpdateFacing(DungeonInputState input)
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
