using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Providers;

/// <summary>
/// Generates empty-space content for segments in Galaxy or SolarSystem regions
/// that are not covered by any inner region (pure void).
/// </summary>
public sealed class SpaceContentProvider : ISegmentContentProvider
{
    private readonly int _segmentSizeTiles;

    public SpaceContentProvider(int segmentSizeTiles)
    {
        _segmentSizeTiles = segmentSizeTiles;
    }

    // BaseTileKind defaults to Space via the interface default implementation.

    public ISegmentVolume CreateVolume(SegmentAddress address, int size, Region region, CelestialBodyState? body)
        => new UniformSegmentVolume(address, size, SegmentTileKind.Space);

    public ISegmentContent Generate(SegmentGenerationContext context)
    {
        var size = _segmentSizeTiles;
        var seed = context.Segment.DerivedSeed;

        // Empty space: all density values < 0
        var map = new DensityMap(size, size);
        for (var i = 0; i < map.Density.Length; i++)
            map.Density[i] = -1f;

        // All-floor tile map
        var tileMap = new TileMap(size, size);
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
            tileMap.Tiles[y][x] = TileType.Floor;

        var player = new PlaceholderEntity(EntityId.New(), 0f, 0f);
        var world = new SegmentWorld(map, player);

        return SegmentContent.CreateSimple(map, tileMap, world, seed);
    }
}
