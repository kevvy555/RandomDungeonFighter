using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Multi-layer dungeon map validation, tile specs, and exposure depth for arena segments.
/// </summary>
public static class GameSessionLayerMapPolicy
{
    public const float DefaultWallDurability = 100f;
    public const float DefaultFloorDurability = 50f;
    public const string BrokenRockObjectType = "BrokenRock";
    public const string FloorObjectType = "Floor";
    public const string WallObjectType = "Wall";

    public static bool IsPlayerTileInBounds(int tileX, int tileY, int mapWidth, int mapHeight)
        => tileX >= 0 && tileY >= 0 && tileX < mapWidth && tileY < mapHeight;

    public static bool ShouldSyncActiveLayer(int playerLayer, int activeMapLayer)
        => playerLayer != activeMapLayer;

    public static int ComputeTargetLayer(int playerLayer, int delta, int totalLayers)
        => Math.Clamp(playerLayer + delta, 0, totalLayers - 1);

    public static bool IsLayerChangeRequested(int playerLayer, int targetLayer)
        => targetLayer != playerLayer;

    public static bool CanDescendToLayer(int delta, int targetLayer, int exposedDepthAtTile)
        => delta <= 0 || targetLayer <= exposedDepthAtTile;

    public static bool IsDensityWall(float densitySample)
        => densitySample > 0f;

    public static bool IsFloorAttackAdjacent(int tileX, int tileY, int playerTileX, int playerTileY)
    {
        var distX = MathF.Abs(tileX - playerTileX);
        var distY = MathF.Abs(tileY - playerTileY);
        return distX <= 1 && distY <= 1;
    }

    public static bool IsAttackCoordinateValid(int tileX, int tileY, int[][] exposedDepthRows)
    {
        if (tileY < 0 || tileY >= exposedDepthRows.Length)
            return false;
        if (tileX < 0 || tileX >= exposedDepthRows[tileY].Length)
            return false;
        return true;
    }

    public static void ApplyBrokenRockWalkable(Tile tile)
    {
        tile.TileType = TileType.Floor;
        tile.ObjectType = BrokenRockObjectType;
        tile.IsWalkable = true;
        tile.Durability = 0f;
        tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);
    }

    public static void ApplyFloorWalkable(Tile tile)
    {
        tile.TileType = TileType.Floor;
        tile.ObjectType = FloorObjectType;
        tile.IsWalkable = true;
        tile.Durability = 0f;
        tile.MaxDurability = Math.Max(tile.MaxDurability, 0f);
    }

    public static Tile CreateTileFromDensitySample(
        int gridX,
        int gridY,
        int layerDepth,
        int tileVariant,
        float densitySample)
    {
        var isWall = IsDensityWall(densitySample);
        return new Tile
        {
            GridX = gridX,
            GridY = gridY,
            LayerDepth = layerDepth,
            TileVariant = tileVariant,
            TileType = isWall ? TileType.Wall : TileType.Floor,
            IsWalkable = !isWall,
            IsDestructible = true,
            Durability = isWall ? DefaultWallDurability : DefaultFloorDurability,
            MaxDurability = isWall ? DefaultWallDurability : DefaultFloorDurability,
            ObjectType = isWall ? WallObjectType : FloorObjectType
        };
    }

    public static bool IsBottomLayer(int layerDepth, int totalLayers)
        => layerDepth >= totalLayers - 1;

    public static bool TryGetNextExposedLayer(int currentExposedDepth, int totalLayers, out int nextDepth)
    {
        nextDepth = currentExposedDepth + 1;
        return nextDepth < totalLayers;
    }

    public static bool ShouldRefreshActiveCollision(int layerDepth, int activeMapLayer)
        => layerDepth == activeMapLayer;

    public static float DensityForTileType(TileType tileType)
        => tileType == TileType.Floor ? -1f : 1f;
}
