using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using System;
using System.Collections.Generic;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

public sealed class GameSession
{
    /// <summary>
    /// The spatial manager for this session when using world navigation (e.g. celestial body, loaded saves).
    /// May be null for minimal sessions such as the arena.
    /// </summary>
    public SpatialManager? Spatial { get; init; }

    /// <summary>
    /// The active segment content when using <see cref="Spatial"/>. May be null when not in spatial mode.
    /// </summary>
    public SegmentContent? SegmentContent { get; internal set; }

    /// <summary>
    /// Rectangular multi-segment dungeon layout when present. Typically null for celestial-body and arena sessions.
    /// </summary>
    public DungeonLayout? Layout { get; init; }
    public EntityId CharacterId { get; }

    public SessionConfig Config { get; }
    public GameRunMode RunMode { get; }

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
    /// Only populated for sessions created via <see cref="GameStartPipeline"/>.
    /// </summary>
    public Dictionary<Guid, CelestialBodyState> SphereDigStates { get; } = [];

    /// <summary>
    /// Dungeon scenario data keyed by celestial body region and dungeon index. Populated after dungeon generation or load.
    /// </summary>
    public Dictionary<DungeonScenarioKey, DungeonScenario> DungeonScenarios { get; } = new();

    /// <summary>
    /// Looks up a scenario for the given body and dungeon index.
    /// </summary>
    public bool TryGetDungeonScenario(Guid celestialBodyRegionId, int dungeonIndex, out DungeonScenario? scenario)
        => DungeonScenarios.TryGetValue(new DungeonScenarioKey(celestialBodyRegionId, dungeonIndex), out scenario);

    /// <summary>
    /// Snapshot of <see cref="GameSessionController"/> mode/position state.
    /// Populated just before leaving the gameplay scene so the controller
    /// can be reconstructed at the same position when the scene is re-entered.
    /// </summary>
    public ControllerSnapshot? LastControllerSnapshot { get; set; }

    /// <summary>
    /// Set when the session was reconstructed from a save that included persisted controller state.
    /// Cleared after the gameplay scene finishes resume bootstrap.
    /// </summary>
    public bool ResumedFromSave { get; set; }

    /// <summary>
    /// Returns the <see cref="CelestialBodyState"/> for a given sphere region, or null if not tracked.
    /// </summary>
    public CelestialBodyState? GetDigState(Guid regionId)
        => SphereDigStates.TryGetValue(regionId, out var state) ? state : null;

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
        GameRunMode runMode,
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
        RunMode = runMode;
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

}
