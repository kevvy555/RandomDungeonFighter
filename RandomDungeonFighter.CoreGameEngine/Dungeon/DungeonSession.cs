using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public sealed class DungeonSession
{
    /// <summary>
    /// The spatial manager for this session. Null when created via legacy <see cref="Create"/> path.
    /// </summary>
    public SpatialManager? Spatial { get; init; }

    /// <summary>
    /// The dungeon segment content backing this session. Null when created via legacy path.
    /// </summary>
    public DungeonSegmentContent? SegmentContent { get; init; }
    public EntityId CharacterId { get; }

    public DungeonSessionConfig Config { get; }

    public DungeonDensityMap Map { get; }

    public DungeonMap TileMap { get; }

    public DungeonTileLayer TileLayer { get; }

    public DungeonWorld World { get; }

    /// <summary>
    /// Multiple maps for each level (index 0 = topmost layer, higher indices = deeper).
    /// Maps are generated lazily when first needed.
    /// </summary>
    public DungeonDensityMap[] LevelMaps { get; }

    /// <summary>
    /// Multiple tile maps for each level.
    /// Maps are generated lazily when first needed.
    /// </summary>
    public DungeonMap[] LevelTileMaps { get; }

    /// <summary>
    /// Tracks which level maps have been generated. Index true = map generated.
    /// </summary>
    public bool[] GeneratedLayers { get; }

    /// <summary>
    /// Random depth (number of layers) for this level.
    /// </summary>
    public int TotalLayers { get; }

    /// <summary>
    /// Tracks the topmost exposed layer at each (X, Y) coordinate.
    /// ExposedLayerDepth[y][x] ranges from 0 (topmost) to TotalLayers - 1 (bottom).
    /// When a tile is destroyed, this decrements, exposing the next layer below.
    /// </summary>
    public int[][] ExposedLayerDepth { get; }

    /// <summary>
    /// Generator instance for lazy layer generation.
    /// </summary>
    private readonly DungeonDensityGenerator _layerGenerator = new();

    /// <summary>
    /// Config used for lazy layer generation.
    /// </summary>
    private readonly DungeonSessionConfig _config;

    /// <summary>
    /// Base seed for generating layers (used to compute per-layer seeds).
    /// </summary>
    private readonly int _baseSeed;

    /// <summary>
    /// Random generator for tile variants.
    /// </summary>
    private readonly Random _variantRandom;

    /// <summary>
    /// Tile variant per layer (ensures each layer uses a consistent tile).
    /// </summary>
    private readonly int[] _layerTileVariants;
    private readonly bool[] _layerHasMap;

    public static readonly string[] TileVariantNames =
    [
        "A_digital_pixel_art_top-down_seamless_texture_show",
        "A_pixel_art_top-down_dungeon_floor_tile_depicts_an",
        "A_pixel_art_top-down_dungeon_floor_tile_features_w",
        "A_pixel_art_top-down_seamless_dungeon_floor_tile_f",
        "A_pixel_art_top-down_seamless_texture_of_stone_dun",
        "MarbleTile"
    ];

    public DungeonSession(
        EntityId characterId,
        DungeonSessionConfig config,
        DungeonDensityMap map,
        DungeonMap tileMap,
        DungeonTileLayer tileLayer,
        DungeonWorld world,
        DungeonDensityMap[] levelMaps,
        DungeonMap[] levelTileMaps,
        bool[] generatedLayers,
        int totalLayers,
        int[][] exposedLayerDepth,
        int baseSeed,
        int[] layerTileVariants,
        bool[] layerHasMap)
    {
        CharacterId = characterId;
        Config = config;
        Map = map;
        TileMap = tileMap;
        TileLayer = tileLayer;
        World = world;
        LevelMaps = levelMaps;
        LevelTileMaps = levelTileMaps;
        GeneratedLayers = generatedLayers;
        TotalLayers = totalLayers;
        ExposedLayerDepth = exposedLayerDepth;
        _config = config;
        _baseSeed = baseSeed;
        _variantRandom = new Random(baseSeed);
        _layerTileVariants = layerTileVariants;
        _layerHasMap = layerHasMap;
    }

    /// <summary>
    /// Gets the tile variant for a specific layer (0-5). Ensures each layer uses a consistent tile.
    /// </summary>
    public int GetLayerTileVariant(int layerDepth)
    {
        const int totalVariants = 6;

        if (layerDepth < 0 || layerDepth >= TotalLayers)
            return 0;

        var existing = _layerTileVariants[layerDepth];
        if (existing >= 0)
            return existing;

        var usedVariants = new HashSet<int>();
        for (var i = 0; i < layerDepth; i++)
        {
            var used = _layerTileVariants[i];
            if (used >= 0)
                usedVariants.Add(used);
        }

        int nextVariant;
        if (usedVariants.Count >= totalVariants)
        {
            nextVariant = _variantRandom.Next(totalVariants);
        }
        else
        {
            do
            {
                nextVariant = _variantRandom.Next(totalVariants);
            } while (usedVariants.Contains(nextVariant));
        }

        _layerTileVariants[layerDepth] = nextVariant;
        return nextVariant;
    }

    public string GetLayerTileVariantName(int layerDepth)
    {
        var variant = GetLayerTileVariant(layerDepth);
        if (variant < 0 || variant >= TileVariantNames.Length)
            return "Unknown";
        return TileVariantNames[variant];
    }

    public static DungeonSession Create(EntityId characterId, DungeonSessionConfig config)
    {
        var rng = new Random(config.Seed);
        var totalLevels = rng.Next(config.MinLevelCount, config.MaxLevelCount + 1);
        var levelDepths = new int[totalLevels];
        var totalLayers = 0;
        for (var i = 0; i < totalLevels; i++)
        {
            var rockLayers = rng.Next(config.MinRockLayersPerLevel, config.MaxRockLayersPerLevel + 1);
            levelDepths[i] = 1 + rockLayers;
            totalLayers += levelDepths[i];
        }

        DebugLog.Log("=== DUNGEON SESSION CREATED ===");
        DebugLog.Log($"Total levels: {totalLevels}, Total layers: {totalLayers}");
        DebugLog.Log($"Seed: {config.Seed}");
        DebugLog.Log($"Level range: {config.MinLevelCount}-{config.MaxLevelCount}, Rock layers per level: {config.MinRockLayersPerLevel}-{config.MaxRockLayersPerLevel}");
        DebugLog.Log("Generating Layer 0 immediately, deeper layers will be generated on-demand");
        DebugLog.Log("================================");

        // Pre-allocate arrays for all layers, but only generate Layer 0 upfront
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
            {
                layerHasMap[layerIndex + offset] = false;
            }

            DebugLog.Log($"Level {level + 1}/{totalLevels}: depth {depth}, map layer {layerIndex}");
            layerIndex += depth;
        }

        var gen = new DungeonDensityGenerator();

        // Only generate Layer 0 upfront
        {
            var layerSeed = config.Seed; // Layer 0 uses base seed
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
            var tileMap = new DungeonMap(config.Width, config.Height);
            levelTileMaps[0] = tileMap;
            generatedLayers[0] = true;

            // Assign a consistent tile variant for layer 0
            var variantRandom = new Random(config.Seed + 7919);
            layerTileVariants[0] = variantRandom.Next(6);
        }

        // Leave other layers uninitialized - will be generated on-demand
        for (int i = 1; i < totalLayers; i++)
        {
            generatedLayers[i] = false;
        }

        // Use first layer as source data, but keep primary maps separate
        var baseLayerMap = levelMaps[0];
        var baseLayerTileMap = levelTileMaps[0];

        var tileLayer = new DungeonTileLayer();

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        const float defaultDoorDurability = 60f;

        // Initialize ExposedLayerDepth: start with topmost layer (0) exposed everywhere
        var exposedLayerDepth = new int[config.Height][];
        for (int y = 0; y < config.Height; y++)
        {
            exposedLayerDepth[y] = new int[config.Width];
            for (int x = 0; x < config.Width; x++)
            {
                exposedLayerDepth[y][x] = 0; // Topmost layer initially exposed
            }
        }

        // Instantiate tiles for the topmost layer (layer 0)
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
                    LayerDepth = 0, // Topmost layer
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
                // Also instantiate floor tiles so they can be damaged
                var tile = new DungeonTile
                {
                    GridX = x,
                    GridY = y,
                    LayerDepth = 0, // Topmost layer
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

        var primaryMap = new DungeonDensityMap(config.Width, config.Height);
        Array.Copy(baseLayerMap.Density, primaryMap.Density, baseLayerMap.Density.Length);
        var primaryTileMap = new DungeonMap(config.Width, config.Height);
        for (var y = 0; y < baseLayerTileMap.Height; y++)
        for (var x = 0; x < baseLayerTileMap.Width; x++)
        {
            primaryTileMap.Tiles[y][x] = baseLayerTileMap.Tiles[y][x];
        }

        var start = DungeonSpawn.FindFirstFloor(baseLayerMap);
        var player = WorldAdapter.CreateEntity(characterId, start.X + 0.5f, start.Y + 0.5f);
        var world = new DungeonWorld(primaryMap, player);

        return new DungeonSession(
            characterId,
            config,
            primaryMap,
            primaryTileMap,
            tileLayer,
            world,
            levelMaps,
            levelTileMaps,
            generatedLayers, // Use the array we created with only Layer 0 marked as generated
            totalLayers,
            exposedLayerDepth,
            config.Seed,
            layerTileVariants,
            layerHasMap);
    }

    /// <summary>
    /// Generates a specific layer on-demand (lazy loading).
    /// </summary>
    public void GenerateLayer(int layerIndex)
    {
        if (layerIndex < 0 || layerIndex >= TotalLayers)
            return;

        if (GeneratedLayers[layerIndex])
            return; // Already generated

        DebugLog.Log($"Lazy-generating layer {layerIndex}...");

        DungeonDensityMap map;
        if (_layerHasMap[layerIndex])
        {
            var layerSeed = _baseSeed + layerIndex * 1000;
            map = _layerGenerator.Generate2(
                _config.Width,
                _config.Height,
                layerSeed,
                _config.RoomCount,
                _config.MinRoomSize / 2,
                _config.MaxRoomSize / 2,
                _config.EnableCircles,
                _config.EnableSquares,
                _config.EnableRectangles,
                _config.EnablePolygons,
                _config.MinPassageWidth,
                _config.MaxPassageWidth);
        }
        else
        {
            map = new DungeonDensityMap(_config.Width, _config.Height);
            for (var y = 0; y < _config.Height; y++)
            for (var x = 0; x < _config.Width; x++)
                map.At(x, y) = 1f;
        }

        LevelMaps[layerIndex] = map;
        LevelTileMaps[layerIndex] = new DungeonMap(_config.Width, _config.Height);
        GeneratedLayers[layerIndex] = true;

        // Ensure this layer has a consistent tile variant assigned
        GetLayerTileVariant(layerIndex);

        var layerKind = _layerHasMap[layerIndex] ? "Map" : "Rock";
        DebugLog.Log($"Layer {layerIndex} generated successfully! Type: {layerKind}");
    }

    public bool IsMapLayer(int layerDepth)
    {
        if (layerDepth < 0 || layerDepth >= TotalLayers)
            return false;
        return _layerHasMap[layerDepth];
    }

    public void ApplyLayerToPrimaryMap(int layerDepth)
    {
        if (layerDepth < 0 || layerDepth >= TotalLayers)
            return;

        if (!GeneratedLayers[layerDepth])
            GenerateLayer(layerDepth);

        var source = LevelMaps[layerDepth];
        if (source is null)
            return;

        Array.Copy(source.Density, Map.Density, source.Density.Length);

        var sourceTileMap = LevelTileMaps[layerDepth];
        if (sourceTileMap is null)
            return;

        for (var y = 0; y < sourceTileMap.Height; y++)
        for (var x = 0; x < sourceTileMap.Width; x++)
        {
            TileMap.Tiles[y][x] = sourceTileMap.Tiles[y][x];
        }
    }

    /// <summary>
    /// Creates a DungeonSession backed by the spatial engine.
    /// Sets up a SpatialManager with the default region tree (v4 req 21.1)
    /// and generates the initial segment via DungeonContentProvider.
    /// </summary>
    public static DungeonSession CreateWithSpatial(EntityId characterId, DungeonSessionConfig config)
    {
        var spatial = new SpatialManager(config.Seed);

        // Build the default region tree: Galaxy > SolarSystem > CelestialBody > Dungeon
        var origin = SegmentAddress.Origin;
        var singleBounds = new RegionBounds(origin, origin);

        var galaxy = new Region(
            Guid.NewGuid(), "Default Galaxy", RegionType.Galaxy,
            singleBounds, SeedDeriver.DeriveRegionSeed(config.Seed, Guid.Empty));

        var solarSystem = new Region(
            Guid.NewGuid(), "Default System", RegionType.SolarSystem,
            singleBounds, SeedDeriver.DeriveRegionSeed(galaxy.DerivedSeed, Guid.Empty),
            parent: galaxy);

        var body = new Region(
            Guid.NewGuid(), "Dungeon Planet", RegionType.CelestialBody,
            singleBounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, Guid.Empty),
            parent: solarSystem);

        var dungeon = new Region(
            Guid.NewGuid(), "The Dungeon", RegionType.Dungeon,
            singleBounds, SeedDeriver.DeriveRegionSeed(body.DerivedSeed, Guid.Empty),
            parent: body);

        spatial.AddRootRegion(galaxy);

        // Register the dungeon content provider
        var provider = new DungeonContentProvider(config, characterId);
        spatial.RegisterContentProvider(RegionType.Dungeon, provider);

        // Activate the single segment at origin
        spatial.ActivateSegment(origin);

        var segment = spatial.GetOrCreateSegment(origin);
        var content = (DungeonSegmentContent)segment.Content!;

        return new DungeonSession(
            characterId,
            config,
            content.Map,
            content.TileMap,
            content.TileLayer,
            content.World,
            content.LevelMaps,
            content.LevelTileMaps,
            content.GeneratedLayers,
            content.TotalLayers,
            content.ExposedLayerDepth,
            content.BaseSeed,
            content.LayerTileVariants,
            content.LayerHasMap)
        {
            Spatial = spatial,
            SegmentContent = content
        };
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
                        TileVariant = 0, // Doors always use variant 0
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
