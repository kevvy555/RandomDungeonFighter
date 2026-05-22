using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Regions;

[TestFixture]
public sealed class AabbRegionShapeTest
{
    [Test]
    public void Overlaps_delegates_to_bounding_box()
    {
        var bounds = new RegionBounds(
            new SegmentAddress(1, 1, 0),
            new SegmentAddress(3, 3, 0));
        var shape = new AabbRegionShape(bounds);

        Assert.That(shape.Overlaps(new SegmentAddress(2, 2, 0)), Is.True);
        Assert.That(shape.ComputeTileMask(new SegmentAddress(2, 2, 0), 16), Is.Null);
    }
}
