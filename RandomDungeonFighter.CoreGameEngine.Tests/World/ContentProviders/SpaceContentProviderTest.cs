using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.ContentProviders;

[TestFixture]
public sealed class SpaceContentProviderTest
{
    [Test]
    public void Generate_produces_walkable_void_tiles()
    {
        const int size = 3;
        var buffer = new SegmentTileBuffer(size);
        var bounds = new RegionBounds(SegmentAddress.Origin, new SegmentAddress(size - 1, size - 1, 0));
        var region = new Region(Guid.NewGuid(), "Void", RegionType.Galaxy, bounds, derivedSeed: 1);
        var segment = new Segment(SegmentAddress.Origin, derivedSeed: 2);
        var context = new SegmentGenerationContext
        {
            Segment = segment,
            Region = region,
            RegionStack = new[] { region },
            Buffer = buffer,
        };

        var content = (SegmentContent)new SpaceContentProvider(size).Generate(context);

        Assert.Multiple(() =>
        {
            Assert.That(content.TileMap.Tiles[0][0], Is.EqualTo(TileType.Floor));
            Assert.That(content.Map.At(0, 0), Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(content.BaseSeed, Is.EqualTo(2));
        });
    }
}
