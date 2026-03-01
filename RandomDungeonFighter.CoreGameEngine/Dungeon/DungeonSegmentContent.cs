using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

/// <summary>
/// Content produced by <see cref="DungeonContentProvider"/> for a single dungeon segment.
/// Implements <see cref="ISegmentContent"/> so it can be stored on a <see cref="Segment"/>.
/// Wraps the existing dungeon data structures without modifying them.
/// </summary>
public sealed class DungeonSegmentContent : ISegmentContent
{
    /// <summary>Primary density map used for collision (active layer is copied here).</summary>
    public DungeonDensityMap Map { get; }

    /// <summary>Primary tile map (active layer is copied here).</summary>
    public DungeonMap TileMap { get; }

    /// <summary>Tile storage for all layers.</summary>
    public DungeonTileLayer TileLayer { get; }

    /// <summary>World instance (density map + distance field + player movement).</summary>
    public DungeonWorld World { get; }

    /// <summary>Density maps per layer — generated lazily.</summary>
    public DungeonDensityMap[] LevelMaps { get; }

    /// <summary>Tile maps per layer — generated lazily.</summary>
    public DungeonMap[] LevelTileMaps { get; }

    /// <summary>Tracks which layers have been generated.</summary>
    public bool[] GeneratedLayers { get; }

    /// <summary>Total number of layers in this dungeon.</summary>
    public int TotalLayers { get; }

    /// <summary>
    /// Topmost exposed layer at each (X, Y). Ranges from 0 (topmost) to TotalLayers - 1.
    /// </summary>
    public int[][] ExposedLayerDepth { get; }

    /// <summary>Tile variant assigned to each layer (-1 = not yet assigned).</summary>
    public int[] LayerTileVariants { get; }

    /// <summary>Whether each layer has a unique map (true) or is solid rock (false).</summary>
    public bool[] LayerHasMap { get; }

    /// <summary>Base seed for this dungeon segment (used for per-layer seed derivation).</summary>
    public int BaseSeed { get; }

    /// <summary>The configuration used to generate this content.</summary>
    public DungeonSessionConfig Config { get; }

    public DungeonSegmentContent(
        DungeonDensityMap map,
        DungeonMap tileMap,
        DungeonTileLayer tileLayer,
        DungeonWorld world,
        DungeonDensityMap[] levelMaps,
        DungeonMap[] levelTileMaps,
        bool[] generatedLayers,
        int totalLayers,
        int[][] exposedLayerDepth,
        int[] layerTileVariants,
        bool[] layerHasMap,
        int baseSeed,
        DungeonSessionConfig config)
    {
        Map = map;
        TileMap = tileMap;
        TileLayer = tileLayer;
        World = world;
        LevelMaps = levelMaps;
        LevelTileMaps = levelTileMaps;
        GeneratedLayers = generatedLayers;
        TotalLayers = totalLayers;
        ExposedLayerDepth = exposedLayerDepth;
        LayerTileVariants = layerTileVariants;
        LayerHasMap = layerHasMap;
        BaseSeed = baseSeed;
        Config = config;
    }
}
