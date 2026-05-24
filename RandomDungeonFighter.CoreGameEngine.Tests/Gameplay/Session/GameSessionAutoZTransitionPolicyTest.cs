using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionAutoZTransitionPolicyTest
{
    [Test]
    public void ShouldAttemptTransition_false_when_no_movement()
    {
        var result = GameSessionAutoZTransitionPolicy.ShouldAttemptTransition(
            0, InputState.None, 5f, 5f, 0.5f, (_, _) => false);
        Assert.That(result, Is.False);
    }

    [Test]
    public void ShouldAttemptTransition_true_when_probe_blocked()
    {
        var result = GameSessionAutoZTransitionPolicy.ShouldAttemptTransition(
            0, new InputState(true, false, false, false), 5f, 5f, 0.5f,
            (px, py) => px > 5.1f);
        Assert.That(result, Is.True);
    }

    [Test]
    public void ZLevelSearchOrder_prefers_toward_sphere_center_from_above()
    {
        var order = GameSessionAutoZTransitionPolicy.ZLevelSearchOrder(zSliceZ: 1.0, sphereCenterZ: 0.0);
        Assert.That(order[0], Is.EqualTo(-1));
        Assert.That(order[1], Is.EqualTo(1));
    }

    [Test]
    public void ZLevelSearchOrder_prefers_toward_sphere_center_from_below()
    {
        var order = GameSessionAutoZTransitionPolicy.ZLevelSearchOrder(zSliceZ: -1.0, sphereCenterZ: 0.0);
        Assert.That(order[0], Is.EqualTo(1));
        Assert.That(order[1], Is.EqualTo(-1));
    }

    [Test]
    public void CanTransitionToZ_requires_both_tiles_inside_sphere()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var inside = GameSessionAutoZTransitionPolicy.CanTransitionToZ(
            sphere, seg, segmentSizeTiles: 64, 32, 32, 32, 32, candidateZ: 0);
        Assert.That(inside, Is.True);
    }
}
