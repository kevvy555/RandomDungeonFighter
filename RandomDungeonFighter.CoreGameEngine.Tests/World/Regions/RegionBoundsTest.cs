using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Regions;

[TestFixture]
public sealed class RegionBoundsTest
{
    [Test]
    public void Contains_returns_true_for_address_inside_box()
    {
        var bounds = new RegionBounds(
            new SegmentAddress(0, 0, 0),
            new SegmentAddress(10, 10, 2));

        Assert.That(bounds.Contains(new SegmentAddress(5, 5, 1)), Is.True);
        Assert.That(bounds.Contains(new SegmentAddress(11, 5, 1)), Is.False);
    }

    [Test]
    public void Union_expands_to_include_both_boxes()
    {
        var a = new RegionBounds(new SegmentAddress(0, 0, 0), new SegmentAddress(2, 2, 0));
        var b = new RegionBounds(new SegmentAddress(5, 5, 0), new SegmentAddress(7, 7, 0));

        var union = RegionBounds.Union(a, b);

        Assert.Multiple(() =>
        {
            Assert.That(union.Min.SegX, Is.EqualTo(0));
            Assert.That(union.Max.SegX, Is.EqualTo(7));
            Assert.That(union.Max.SegY, Is.EqualTo(7));
        });
    }
}
