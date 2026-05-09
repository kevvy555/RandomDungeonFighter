using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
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
/// Gameplay-ready content for a single segment.
/// Implements <see cref="ISegmentContent"/> so it can be stored on a <see cref="Segment"/>.
/// All content providers (rock, space, dungeon, etc.) produce this type.
/// </summary>
public sealed class SegmentContent : ISegmentContent
{
    /// <summary>Primary density map used for collision (active layer is copied here).</summary>
    public DensityMap Map { get; }

    /// <summary>Primary tile map (active layer is copied here).</summary>
    public TileMap TileMap { get; }

    /// <summary>Tile storage for all layers.</summary>
    public TileLayer TileLayer { get; }

    /// <summary>World instance (density map + distance field + player movement).</summary>
    public SegmentWorld World { get; }

    /// <summary>Density maps per layer � generated lazily.</summary>
    public DensityMap[] LevelMaps { get; }

    /// <summary>Tile maps per layer � generated lazily.</summary>
    public TileMap[] LevelTileMaps { get; }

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

    /// <summary>The configuration used to generate this content (null for non-session content).</summary>
    public SessionConfig? Config { get; }

    public SegmentContent(
        DensityMap map,
        TileMap tileMap,
        TileLayer tileLayer,
        SegmentWorld world,
        DensityMap[] levelMaps,
        TileMap[] levelTileMaps,
        bool[] generatedLayers,
        int totalLayers,
        int[][] exposedLayerDepth,
        int[] layerTileVariants,
        bool[] layerHasMap,
        int baseSeed,
        SessionConfig? config = null)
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

    /// <summary>
    /// Creates a single-layer <see cref="SegmentContent"/> suitable for non-dungeon providers
    /// (rock, space, etc.) that need only a density map, tile map, and world.
    /// </summary>
    public static SegmentContent CreateSimple(
        DensityMap map,
        TileMap tileMap,
        SegmentWorld world,
        int baseSeed)
    {
        var size = map.Width;
        var exposedDepth = new int[size][];
        for (var y = 0; y < size; y++)
            exposedDepth[y] = new int[size];

        return new SegmentContent(
            map: map,
            tileMap: tileMap,
            tileLayer: new TileLayer(),
            world: world,
            levelMaps: [map],
            levelTileMaps: [tileMap],
            generatedLayers: [true],
            totalLayers: 1,
            exposedLayerDepth: exposedDepth,
            layerTileVariants: [0],
            layerHasMap: [true],
            baseSeed: baseSeed);
    }
}
