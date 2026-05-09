using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.ContentProviders;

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
