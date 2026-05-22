using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.ContentProviders;

[TestFixture]
public sealed class RockContentProviderTest
{
    private static SegmentGenerationContext CreateRockContext(bool walkable)
    {
        const int size = 4;
        var buffer = new SegmentTileBuffer(size);
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
            buffer.Tiles[y, x] = SegmentTileKind.Rock;

        var bounds = new RegionBounds(SegmentAddress.Origin, new SegmentAddress(size - 1, size - 1, 0));
        var region = new Region(Guid.NewGuid(), "RockBody", RegionType.CelestialBody, bounds, derivedSeed: 7);
        var segment = new Segment(SegmentAddress.Origin, derivedSeed: 99);

        return new SegmentGenerationContext
        {
            Segment = segment,
            Region = region,
            RegionStack = new[] { region },
            Buffer = buffer,
        };
    }

    [Test]
    public void BaseTileKind_is_rock()
    {
        var provider = new RockContentProvider(segmentSizeTiles: 4);
        Assert.That(provider.BaseTileKind, Is.EqualTo(SegmentTileKind.Rock));
    }

    [Test]
    public void Generate_solid_rock_marks_walls_and_positive_density()
    {
        var provider = new RockContentProvider(segmentSizeTiles: 4, walkable: false);
        var content = (SegmentContent)provider.Generate(CreateRockContext(walkable: false));

        Assert.Multiple(() =>
        {
            Assert.That(content.TileMap.Tiles[0][0], Is.EqualTo(TileType.Wall));
            Assert.That(content.Map.At(0, 0), Is.EqualTo(1f).Within(1e-5f));
        });
    }

    [Test]
    public void Generate_walkable_rock_marks_floor_and_negative_density()
    {
        var provider = new RockContentProvider(segmentSizeTiles: 4, walkable: true);
        var content = (SegmentContent)provider.Generate(CreateRockContext(walkable: true));

        Assert.Multiple(() =>
        {
            Assert.That(content.TileMap.Tiles[0][0], Is.EqualTo(TileType.Floor));
            Assert.That(content.Map.At(0, 0), Is.EqualTo(-1f).Within(1e-5f));
        });
    }
}
