using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GameSession
{
    /// <summary>
    /// The spatial manager for this session. Null when created via legacy <see cref="Create"/> path.
    /// </summary>
    public SpatialManager? Spatial { get; init; }

    /// <summary>
    /// The dungeon segment content backing this session. Null when created via legacy path.
    /// </summary>
    public SegmentContent? SegmentContent { get; internal set; }

    /// <summary>
    /// The layout of dungeon segments. Null when created via legacy path.
    /// </summary>
    public DungeonLayout? Layout { get; init; }
    public EntityId CharacterId { get; }

    public SessionConfig Config { get; }

    public DensityMap Map { get; private set; }

    public TileMap TileMap { get; private set; }

    public TileLayer TileLayer { get; private set; }

    public SegmentWorld World { get; private set; }

    /// <summary>
    /// Multiple maps for each level (index 0 = topmost layer, higher indices = deeper).
    /// Maps are generated lazily when first needed.
    /// </summary>
    public DensityMap[] LevelMaps { get; private set; }

    /// <summary>
    /// Multiple tile maps for each level.
    /// Maps are generated lazily when first needed.
    /// </summary>
    public TileMap[] LevelTileMaps { get; private set; }

    /// <summary>
    /// Tracks which level maps have been generated. Index true = map generated.
    /// </summary>
    public bool[] GeneratedLayers { get; private set; }

    /// <summary>
    /// Random depth (number of layers) for this level.
    /// </summary>
    public int TotalLayers { get; private set; }

    /// <summary>
    /// Tracks the topmost exposed layer at each (X, Y) coordinate.
    /// ExposedLayerDepth[y][x] ranges from 0 (topmost) to TotalLayers - 1 (bottom).
    /// When a tile is destroyed, this decrements, exposing the next layer below.
    /// </summary>
    public int[][] ExposedLayerDepth { get; private set; }

    /// <summary>
    /// Per-sphere voxel dig state, keyed by the sphere region's <see cref="Region.Id"/>.
    /// Only populated for sessions created via <see cref="CreateOnCelestialBody"/>.
    /// </summary>
    public Dictionary<Guid, CelestialBodyState> SphereDigStates { get; } = [];

    /// <summary>
    /// Dungeon scenario data keyed by <c>DungeonIndex</c>. Populated after dungeon generation.
    /// </summary>
    public Dictionary<int, DungeonScenario> DungeonScenarios { get; } = new();

    /// <summary>
    /// Snapshot of <see cref="GameSessionController"/> mode/position state.
    /// Populated just before leaving the gameplay scene so the controller
    /// can be reconstructed at the same position when the scene is re-entered.
    /// </summary>
    public ControllerSnapshot? LastControllerSnapshot { get; set; }

    /// <summary>
    /// Returns the <see cref="CelestialBodyState"/> for a given sphere region, or null if not tracked.
    /// </summary>
    public CelestialBodyState? GetDigState(Guid regionId)
        => SphereDigStates.TryGetValue(regionId, out var state) ? state : null;

    /// <summary>Creates a physical volume using the same persisted body state as the session.</summary>
    public ISegmentVolume CreateVolume(SegmentAddress address)
        => (Spatial ?? throw new InvalidOperationException("Session has no universal spatial grid."))
            .CreateVolume(address, GetDigState);

    /// <summary>
    /// Generator instance for lazy layer generation.
    /// </summary>
    private readonly DungeonDensityGenerator _layerGenerator = new();

    /// <summary>
    /// Config used for lazy layer generation.
    /// </summary>
    private SessionConfig _config;

    /// <summary>
    /// Base seed for generating layers (used to compute per-layer seeds).
    /// </summary>
    private int _baseSeed;

    /// <summary>
    /// Random generator for tile variants.
    /// </summary>
    private Random _variantRandom;

    /// <summary>
    /// Tile variant per layer (ensures each layer uses a consistent tile).
    /// </summary>
    private int[] _layerTileVariants;
    private bool[] _layerHasMap;

    public static readonly string[] TileVariantNames =
    [
        "A_digital_pixel_art_top-down_seamless_texture_show",
        "A_pixel_art_top-down_dungeon_floor_tile_depicts_an",
        "A_pixel_art_top-down_dungeon_floor_tile_features_w",
        "A_pixel_art_top-down_seamless_dungeon_floor_tile_f",
        "A_pixel_art_top-down_seamless_texture_of_stone_dun",
        "Stairs"
    ];

    public GameSession(
        EntityId characterId,
        SessionConfig config,
        DensityMap map,
        TileMap tileMap,
        TileLayer tileLayer,
        SegmentWorld world,
        DensityMap[] levelMaps,
        TileMap[] levelTileMaps,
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

    public static GameSession Create(EntityId characterId, SessionConfig config)
    {
        var rng = new Random(config.Seed);
        var totalLevels = rng.Next(config.MinLevelCount, config.MaxLevelCount + 1);
        var totalLayers = totalLevels;

        DebugLog.Log("=== DUNGEON SESSION CREATED ===");
        DebugLog.Log($"Total levels: {totalLevels}, Total layers: {totalLayers}");
        DebugLog.Log($"Seed: {config.Seed}");
        DebugLog.Log($"Segment size: {config.SegmentSizeTiles}, Level range: {config.MinLevelCount}-{config.MaxLevelCount}");
        DebugLog.Log("Generating Layer 0 immediately, deeper layers will be generated on-demand");
        DebugLog.Log("================================");

        // Pre-allocate arrays for all layers, but only generate Layer 0 upfront
        var levelMaps = new DensityMap[totalLayers];
        var levelTileMaps = new TileMap[totalLayers];
        var generatedLayers = new bool[totalLayers];
        var layerTileVariants = new int[totalLayers];
        var layerHasMap = new bool[totalLayers];
        for (var i = 0; i < totalLayers; i++)
            layerTileVariants[i] = -1;

        for (var i = 0; i < totalLayers; i++)
        {
            layerHasMap[i] = true;
            DebugLog.Log($"Level {i + 1}/{totalLevels}: map layer {i}");
        }

        var gen = new DungeonDensityGenerator();

        // Only generate Layer 0 upfront
        {
            var layerSeed = config.Seed; // Layer 0 uses base seed
            var map = gen.Generate(
                config.SegmentSizeTiles,
                config.SegmentSizeTiles,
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
            var tileMap = new TileMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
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

        var tileLayer = new TileLayer();

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        const float defaultDoorDurability = 60f;

        // Initialize ExposedLayerDepth: start with topmost layer (0) exposed everywhere
        var exposedLayerDepth = new int[config.SegmentSizeTiles][];
        for (int y = 0; y < config.SegmentSizeTiles; y++)
        {
            exposedLayerDepth[y] = new int[config.SegmentSizeTiles];
            for (int x = 0; x < config.SegmentSizeTiles; x++)
            {
                exposedLayerDepth[y][x] = 0; // Topmost layer initially exposed
            }
        }

        // Instantiate tiles for the topmost layer (layer 0)
        var layer0Variant = layerTileVariants[0];

        for (var y = 0; y < config.SegmentSizeTiles; y++)
        for (var x = 0; x < config.SegmentSizeTiles; x++)
        {
            var isWall = baseLayerMap.Sample(x, y) > 0f;
            baseLayerTileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

            if (isWall)
            {
                var tile = new Tile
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
                var tile = new Tile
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

        var primaryMap = new DensityMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
        Array.Copy(baseLayerMap.Density, primaryMap.Density, baseLayerMap.Density.Length);
        var primaryTileMap = new TileMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
        for (var y = 0; y < baseLayerTileMap.Height; y++)
        for (var x = 0; x < baseLayerTileMap.Width; x++)
        {
            primaryTileMap.Tiles[y][x] = baseLayerTileMap.Tiles[y][x];
        }

        var start = SpawnFinder.FindFirstFloor(baseLayerMap);
        var player = WorldAdapter.CreateEntity(characterId, start.X + 0.5f, start.Y + 0.5f);
        var world = new SegmentWorld(primaryMap, player);

        return new GameSession(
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

        DensityMap map;
        if (_layerHasMap[layerIndex])
        {
            var layerSeed = _baseSeed + layerIndex * 1000;
            map = _layerGenerator.Generate(
                _config.SegmentSizeTiles,
                _config.SegmentSizeTiles,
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
            map = new DensityMap(_config.SegmentSizeTiles, _config.SegmentSizeTiles);
            for (var y = 0; y < _config.SegmentSizeTiles; y++)
            for (var x = 0; x < _config.SegmentSizeTiles; x++)
                map.At(x, y) = 1f;
        }

        LevelMaps[layerIndex] = map;
        LevelTileMaps[layerIndex] = new TileMap(_config.SegmentSizeTiles, _config.SegmentSizeTiles);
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
    /// Swaps the active segment data to the content from a new segment.
    /// Used when the player crosses a segment boundary in spatial mode.
    /// </summary>
    public void SwapActiveSegment(SegmentContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        SegmentContent = content;
        Map = content.Map;
        TileMap = content.TileMap;
        TileLayer = content.TileLayer;
        World = content.World;
        LevelMaps = content.LevelMaps;
        LevelTileMaps = content.LevelTileMaps;
        GeneratedLayers = content.GeneratedLayers;
        TotalLayers = content.TotalLayers;
        ExposedLayerDepth = content.ExposedLayerDepth;
        _baseSeed = content.BaseSeed;
        _layerTileVariants = content.LayerTileVariants;
        _layerHasMap = content.LayerHasMap;
        _config = content.Config ?? Config;
        _variantRandom = new Random(content.BaseSeed);

        DebugLog.Log($"[SEGMENT SWAP] Swapped to segment content (seed={content.BaseSeed}, layers={content.TotalLayers})");
    }

    /// <summary>
    /// Creates a GameSession backed by the spatial engine.
    /// Sets up a SpatialManager with the default region tree (v4 req 21.1)
    /// and generates the initial segment via DungeonContentProvider.
    /// </summary>
    public static GameSession CreateWithSpatial(EntityId characterId, SessionConfig config)
    {
        var spatial = new SpatialManager(config.Seed);
        spatial.SegmentSizeTiles = config.SegmentSizeTiles;

        // Generate the connected dungeon layout
        var layout = DungeonLayout.Generate(config, config.Seed);

        DebugLog.Log($"=== DUNGEON LAYOUT ===");
        DebugLog.Log($"Segments: {layout.Segments.Count}, Bounds: {layout.Bounds}");
        DebugLog.Log($"Spawn: {layout.SpawnSegment}");
        DebugLog.Log($"======================");

        // Build the region tree: Galaxy > SolarSystem > CelestialBody > Dungeon
        // Galaxy/SolarSystem/CelestialBody cover the dungeon bounds (will expand as needed).
        // The Dungeon region covers exactly the layout bounds.
        var origin = SegmentAddress.Origin;
        var dungeonBounds = layout.Bounds;

        // CelestialBody covers the same bounding box (rock fills non-dungeon segments inside it)
        var galaxy = new Region(
            Guid.NewGuid(), config.GalaxyName, RegionType.Galaxy,
            dungeonBounds, SeedDeriver.DeriveRegionSeed(config.Seed, Guid.Empty));

        var solarSystem = new Region(
            Guid.NewGuid(), config.SolarSystemName, RegionType.SolarSystem,
            dungeonBounds, SeedDeriver.DeriveRegionSeed(galaxy.DerivedSeed, Guid.Empty),
            parent: galaxy);

        var body = new Region(
            Guid.NewGuid(), config.CelestialBodyName, RegionType.CelestialBody,
            dungeonBounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, Guid.Empty),
            parent: solarSystem);

        var dungeon = new Region(
            Guid.NewGuid(), config.DungeonName, RegionType.Dungeon,
            dungeonBounds, SeedDeriver.DeriveRegionSeed(body.DerivedSeed, Guid.Empty),
            parent: body);

        spatial.AddRootRegion(galaxy);

        // Register content providers:
        // - Dungeon segments get full dungeon generation
        // - CelestialBody segments (non-dungeon) get solid rock
        var dungeonProvider = new DungeonContentProvider(config, characterId, layout);
        spatial.RegisterContentProvider(RegionType.Dungeon, dungeonProvider);

        var rockProvider = new RockContentProvider(config.SegmentSizeTiles);
        spatial.RegisterContentProvider(RegionType.CelestialBody, rockProvider);

        // Activate the spawn segment
        spatial.ActivateSegment(layout.SpawnSegment);

        var segment = spatial.GetOrCreateSegment(layout.SpawnSegment);
        var content = (SegmentContent)segment.Content!;

        return new GameSession(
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
            SegmentContent = content,
            Layout = layout
        };
    }

    /// <summary>
    /// Creates a GameSession on a basic celestial body (solid rock with a small spawn chamber).
    /// No dungeon layout — just a spherical celestial body the player can explore by mining.
    /// Several celestial bodies are placed at varied 3D positions for inter-body travel testing.
    /// </summary>
    public static GameSession CreateOnCelestialBody(EntityId characterId, SessionConfig config, int minRadius = 1, int maxRadius = 5)
    {
        var spatial = new SpatialManager(config.Seed);
        spatial.SegmentSizeTiles = config.SegmentSizeTiles;

        // Seeded RNG so the same seed always produces the same planet sizes.
        // When min == max all planets are the same size.
        var planetRng = new Random(config.Seed ^ 0x3A7F1B2C);
        int PickRadius() => minRadius >= maxRadius ? minRadius : planetRng.Next(minRadius, maxRadius + 1);

        // Primary sphere centred on the origin segment
        var sphere1Shape = new SphereRegionShape(0.5, 0.5, 0.5, PickRadius());
        var sphere1Bounds = sphere1Shape.BoundingBox;

        // Second sphere (a nearby moon) offset along the X axis
        var sphere2Shape = new SphereRegionShape(10.5, 0.5, 0.5, PickRadius());
        var sphere2Bounds = sphere2Shape.BoundingBox;

        // Gas Giant — far along Y axis
        var sphere3Shape = new SphereRegionShape(0.5, 14.5, 0.5, PickRadius());
        var sphere3Bounds = sphere3Shape.BoundingBox;

        // Ice World — offset in all 3 axes, above the ecliptic
        var sphere4Shape = new SphereRegionShape(-8.5, -5.5, 8.5, PickRadius());
        var sphere4Bounds = sphere4Shape.BoundingBox;

        // Mining Asteroid — small body below the ecliptic
        var sphere5Shape = new SphereRegionShape(5.5, 3.5, -6.5, PickRadius());
        var sphere5Bounds = sphere5Shape.BoundingBox;

        // Distant Star — large, far away in X and Z
        var sphere6Shape = new SphereRegionShape(22.5, 0.5, 16.5, PickRadius());
        var sphere6Bounds = sphere6Shape.BoundingBox;

        // Galaxy and SolarSystem bounds cover all spheres and the space between them
        var systemBounds = RegionBounds.Union(sphere1Bounds, sphere2Bounds);
        systemBounds = RegionBounds.Union(systemBounds, sphere3Bounds);
        systemBounds = RegionBounds.Union(systemBounds, sphere4Bounds);
        systemBounds = RegionBounds.Union(systemBounds, sphere5Bounds);
        systemBounds = RegionBounds.Union(systemBounds, sphere6Bounds);

        var galaxy = new Region(
            Guid.NewGuid(), config.GalaxyName, RegionType.Galaxy,
            systemBounds, SeedDeriver.DeriveRegionSeed(config.Seed, Guid.Empty));

        var solarSystem = new Region(
            Guid.NewGuid(), config.SolarSystemName, RegionType.SolarSystem,
            systemBounds, SeedDeriver.DeriveRegionSeed(galaxy.DerivedSeed, Guid.Empty),
            parent: galaxy);

        var body1 = new Region(
            Guid.NewGuid(), config.CelestialBodyName, RegionType.CelestialBody,
            sphere1Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, Guid.Empty),
            parent: solarSystem,
            shape: sphere1Shape);

        // Deterministic but distinct seed for each body
        var moonSeedId = new Guid("00000000-0000-0000-0000-000000000001");
        var body2 = new Region(
            Guid.NewGuid(), "Nearby Moon", RegionType.CelestialBody,
            sphere2Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, moonSeedId),
            parent: solarSystem,
            shape: sphere2Shape);

        var gasGiantSeedId = new Guid("00000000-0000-0000-0000-000000000002");
        var body3 = new Region(
            Guid.NewGuid(), "Gas Giant", RegionType.CelestialBody,
            sphere3Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, gasGiantSeedId),
            parent: solarSystem,
            shape: sphere3Shape);

        var iceWorldSeedId = new Guid("00000000-0000-0000-0000-000000000003");
        var body4 = new Region(
            Guid.NewGuid(), "Ice World", RegionType.CelestialBody,
            sphere4Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, iceWorldSeedId),
            parent: solarSystem,
            shape: sphere4Shape);

        var asteroidSeedId = new Guid("00000000-0000-0000-0000-000000000004");
        var body5 = new Region(
            Guid.NewGuid(), "Mining Asteroid", RegionType.CelestialBody,
            sphere5Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, asteroidSeedId),
            parent: solarSystem,
            shape: sphere5Shape);

        var distantStarSeedId = new Guid("00000000-0000-0000-0000-000000000005");
        var body6 = new Region(
            Guid.NewGuid(), "Distant Star", RegionType.CelestialBody,
            sphere6Bounds, SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, distantStarSeedId),
            parent: solarSystem,
            shape: sphere6Shape);

        spatial.AddRootRegion(galaxy);

        // Rock fills both celestial bodies (walkable surface); space fills everything else
        spatial.RegisterContentProvider(RegionType.CelestialBody, new RockContentProvider(config.SegmentSizeTiles, walkable: true));
        spatial.RegisterContentProvider(RegionType.Galaxy, new SpaceContentProvider(config.SegmentSizeTiles));

        // Spawn at the origin — fully inside the sphere, uniform walkable rock surface
        var spawnAddress = SegmentAddress.Origin;
        spatial.ActivateSegment(spawnAddress);

        // Generate dungeons inside each celestial body sphere and collect the dig states
        var allBodies = new[] { body1, body2, body3, body4, body5, body6 };
        var digStates = new Dictionary<Guid, CelestialBodyState>();
        var allScenarios = new Dictionary<int, DungeonScenario>();
        foreach (var body in allBodies)
        {
            if (body.Shape is SphereRegionShape bodyShape)
            {
                var dungeonResult = SphereDungeonGenerator.Generate(
                    bodyShape, config, config.SegmentSizeTiles, body.DerivedSeed);
                digStates[body.Id] = dungeonResult.DigState;

                // Build dungeon scenarios from the generated layout
                if (dungeonResult.Layout.Dungeons.Count > 0)
                {
                    var scenarios = DungeonScenarioBuilder.BuildScenarios(
                        dungeonResult.Layout, body.DerivedSeed);
                    foreach (var kvp in scenarios)
                        allScenarios[kvp.Key] = kvp.Value;
                }
            }
            else
            {
                digStates[body.Id] = new CelestialBodyState();
            }
        }

        // Preload neighbour segments so edge collision can sample across boundaries
        spatial.PreloadNeighbours(spawnAddress);

        var segment = spatial.GetOrCreateSegment(spawnAddress);
        var content = (SegmentContent)segment.Content!;

        var size = config.SegmentSizeTiles;
        content.World.Player.Position = new SpatialCoordinate(
            spawnAddress,
            new LocalPosition(size / 2 + 0.5f, size / 2 + 0.5f, 0f));

        var session = new GameSession(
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

        foreach (var (id, state) in digStates)
            session.SphereDigStates[id] = state;

        foreach (var (index, scenario) in allScenarios)
            session.DungeonScenarios[index] = scenario;

        return session;
    }

    private static void PlaceDoors(TileMap tileMap, TileLayer tileLayer, DensityMap densityMap, float doorDurability, int layerDepth)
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
                    var tile = new Tile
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
