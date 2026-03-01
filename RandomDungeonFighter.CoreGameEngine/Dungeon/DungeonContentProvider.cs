using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

/// <summary>
/// Generates dungeon content for a segment (v4 req 6.5).
/// Implements <see cref="ISegmentContentProvider"/> and wraps the existing
/// <see cref="DungeonDensityGenerator"/> without modifying it.
/// </summary>
public sealed class DungeonContentProvider : ISegmentContentProvider
{
    private readonly DungeonSessionConfig _config;
    private readonly EntityId _characterId;

    public DungeonContentProvider(DungeonSessionConfig config, EntityId characterId)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _characterId = characterId;
    }

    public ISegmentContent Generate(Segment segment, BorderConstraints? borders)
    {
        var seed = segment.DerivedSeed;
        var config = _config;

        var rng = new Random(seed);
        var totalLevels = rng.Next(config.MinLevelCount, config.MaxLevelCount + 1);
        var levelDepths = new int[totalLevels];
        var totalLayers = 0;
        for (var i = 0; i < totalLevels; i++)
        {
            var rockLayers = rng.Next(config.MinRockLayersPerLevel, config.MaxRockLayersPerLevel + 1);
            levelDepths[i] = 1 + rockLayers;
            totalLayers += levelDepths[i];
        }

        DebugLog.Log("=== DUNGEON SEGMENT GENERATED ===");
        DebugLog.Log($"Segment: {segment.Address}, Total levels: {totalLevels}, Total layers: {totalLayers}");
        DebugLog.Log($"Seed: {seed}");
        DebugLog.Log("=================================");

        // Pre-allocate arrays for all layers, generate only Layer 0 upfront
        var levelMaps = new DungeonDensityMap[totalLayers];
        var levelTileMaps = new DungeonMap[totalLayers];
        var generatedLayers = new bool[totalLayers];
        var layerTileVariants = new int[totalLayers];
        var layerHasMap = new bool[totalLayers];
        for (var i = 0; i < totalLayers; i++)
            layerTileVariants[i] = -1;

        var layerIndex = 0;
        for (var level = 0; level < totalLevels; level++)
        {
            var depth = levelDepths[level];
            layerHasMap[layerIndex] = true;
            for (var offset = 1; offset < depth; offset++)
                layerHasMap[layerIndex + offset] = false;
            layerIndex += depth;
        }

        var gen = new DungeonDensityGenerator();

        // Generate Layer 0
        {
            var layerSeed = seed;
            var map = gen.Generate2(
                config.Width,
                config.Height,
                layerSeed,
                config.RoomCount,
                config.MinRoomSize / 2,
                config.MaxRoomSize / 2,
                config.EnableCircles,
                config.EnableSquares,
                config.EnableRectangles,
                config.EnablePolygons,
                config.MinPassageWidth,
                config.MaxPassageWidth);

            levelMaps[0] = map;
            levelTileMaps[0] = new DungeonMap(config.Width, config.Height);
            generatedLayers[0] = true;

            var variantRandom = new Random(seed + 7919);
            layerTileVariants[0] = variantRandom.Next(6);
        }

        for (var i = 1; i < totalLayers; i++)
            generatedLayers[i] = false;

        var baseLayerMap = levelMaps[0];
        var baseLayerTileMap = levelTileMaps[0];

        var tileLayer = new DungeonTileLayer();

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        const float defaultDoorDurability = 60f;

        // Initialize ExposedLayerDepth
        var exposedLayerDepth = new int[config.Height][];
        for (var y = 0; y < config.Height; y++)
        {
            exposedLayerDepth[y] = new int[config.Width];
            for (var x = 0; x < config.Width; x++)
                exposedLayerDepth[y][x] = 0;
        }

        // Instantiate tiles for layer 0
        var layer0Variant = layerTileVariants[0];

        for (var y = 0; y < config.Height; y++)
        for (var x = 0; x < config.Width; x++)
        {
            var isWall = baseLayerMap.Sample(x, y) > 0f;
            baseLayerTileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

            if (isWall)
            {
                var tile = new DungeonTile
                {
                    GridX = x,
                    GridY = y,
                    LayerDepth = 0,
                    TileVariant = layer0Variant,
                    TileType = TileType.Wall,
                    IsWalkable = false,
                    IsDestructible = true,
                    Durability = defaultWallDurability,
                    MaxDurability = defaultWallDurability,
                    ObjectType = "Wall"
                };
                tileLayer.ApplyTile(tile, baseLayerTileMap, baseLayerMap);
            }
            else
            {
                var tile = new DungeonTile
                {
                    GridX = x,
                    GridY = y,
                    LayerDepth = 0,
                    TileVariant = layer0Variant,
                    TileType = TileType.Floor,
                    IsWalkable = true,
                    IsDestructible = true,
                    Durability = defaultFloorDurability,
                    MaxDurability = defaultFloorDurability,
                    ObjectType = "Floor"
                };
                tileLayer.ApplyTile(tile, baseLayerTileMap, baseLayerMap);
            }
        }

        PlaceDoors(baseLayerTileMap, tileLayer, baseLayerMap, defaultDoorDurability, layerDepth: 0);

        // Build primary maps (copies for active-layer collision)
        var primaryMap = new DungeonDensityMap(config.Width, config.Height);
        Array.Copy(baseLayerMap.Density, primaryMap.Density, baseLayerMap.Density.Length);
        var primaryTileMap = new DungeonMap(config.Width, config.Height);
        for (var y = 0; y < baseLayerTileMap.Height; y++)
        for (var x = 0; x < baseLayerTileMap.Width; x++)
            primaryTileMap.Tiles[y][x] = baseLayerTileMap.Tiles[y][x];

        // Spawn player
        var start = DungeonSpawn.FindFirstFloor(baseLayerMap);
        var player = WorldAdapter.CreateEntity(_characterId, start.X + 0.5f, start.Y + 0.5f);
        var world = new DungeonWorld(primaryMap, player);

        return new DungeonSegmentContent(
            primaryMap,
            primaryTileMap,
            tileLayer,
            world,
            levelMaps,
            levelTileMaps,
            generatedLayers,
            totalLayers,
            exposedLayerDepth,
            layerTileVariants,
            layerHasMap,
            seed,
            config);
    }

    private static void PlaceDoors(DungeonMap tileMap, DungeonTileLayer tileLayer, DungeonDensityMap densityMap, float doorDurability, int layerDepth)
    {
        for (var y = 1; y < tileMap.Height - 1; y++)
        {
            for (var x = 1; x < tileMap.Width - 1; x++)
            {
                if (tileMap.Tiles[y][x] != TileType.Floor)
                    continue;

                var up = tileMap.Tiles[y - 1][x];
                var down = tileMap.Tiles[y + 1][x];
                var left = tileMap.Tiles[y][x - 1];
                var right = tileMap.Tiles[y][x + 1];

                var verticalDoor = up == TileType.Wall && down == TileType.Wall && left == TileType.Floor && right == TileType.Floor;
                var horizontalDoor = left == TileType.Wall && right == TileType.Wall && up == TileType.Floor && down == TileType.Floor;

                if ((verticalDoor || horizontalDoor) && (x + y) % 7 == 0)
                {
                    tileMap.Doors.Add((x, y));
                    var tile = new DungeonTile
                    {
                        GridX = x,
                        GridY = y,
                        LayerDepth = layerDepth,
                        TileVariant = 0,
                        TileType = TileType.Door,
                        IsWalkable = false,
                        IsOpen = false,
                        IsDestructible = true,
                        Durability = doorDurability,
                        MaxDurability = doorDurability,
                        ObjectType = "Door"
                    };
                    tileLayer.ApplyTile(tile, tileMap, densityMap);
                }
            }
        }
    }
}
