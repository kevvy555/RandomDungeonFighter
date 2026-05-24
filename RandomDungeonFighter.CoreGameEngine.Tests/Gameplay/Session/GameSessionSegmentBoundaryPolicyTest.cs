using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSegmentBoundaryPolicyTest
{
    [Test]
    public void TryGetSegmentCrossing_false_when_inside_segment()
    {
        Assert.That(
            GameSessionSegmentBoundaryPolicy.TryGetSegmentCrossing(32f, 32f, 64, out _),
            Is.False);
    }

    [Test]
    public void TryGetSegmentCrossing_wraps_east_boundary()
    {
        Assert.That(
            GameSessionSegmentBoundaryPolicy.TryGetSegmentCrossing(64.2f, 10f, 64, out var crossing),
            Is.True);
        Assert.That(crossing.DeltaSegX, Is.EqualTo(1));
        Assert.That(crossing.WrappedX, Is.EqualTo(0.2f).Within(1e-5));
    }

    [Test]
    public void ClampToSegmentInterior_keeps_margin_from_edges()
    {
        var (x, y) = GameSessionSegmentBoundaryPolicy.ClampToSegmentInterior(-1f, 100f, 64);
        Assert.That(x, Is.EqualTo(0.5f));
        Assert.That(y, Is.EqualTo(63.5f));
    }

    [Test]
    public void OffsetSegment_applies_delta()
    {
        var seg = new SegmentAddress(1, 2, 0);
        var next = GameSessionSegmentBoundaryPolicy.OffsetSegment(seg, -1, 1);
        Assert.That(next.SegX, Is.EqualTo(0));
        Assert.That(next.SegY, Is.EqualTo(3));
    }
}
