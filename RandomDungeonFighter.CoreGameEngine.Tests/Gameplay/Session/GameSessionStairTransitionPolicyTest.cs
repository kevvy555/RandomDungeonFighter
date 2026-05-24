using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionStairTransitionPolicyTest
{
    [Test]
    public void DirectionFromByte_maps_cardinals()
    {
        Assert.That(GameSessionStairTransitionPolicy.DirectionFromByte(1), Is.EqualTo((1, 0)));
    }

    [Test]
    public void InferStairDirection_finds_lower_tread()
    {
        var dig = new CelestialBodyState();
        dig.SetStairs(10, 10, 5);
        dig.SetStairs(10, 11, 4);
        var dir = GameSessionStairTransitionPolicy.InferStairDirection(dig, 10, 10, 5);
        Assert.That(dir, Is.EqualTo((0, 1)));
    }

    [Test]
    public void TryPlanTransition_descends_when_moving_south_on_south_facing_stairs()
    {
        var dig = new CelestialBodyState();
        dig.SetStairs(10, 10, 5);
        dig.SetDirection(10, 10, 5, 2);
        dig.SetStairs(10, 11, 4);
        dig.SetDug(10, 11, 4);

        var seg = new SegmentAddress(0, 0, 0);
        var plan = GameSessionStairTransitionPolicy.TryPlanTransition(
            dig, new InputState(Up: false, Down: true, Left: false, Right: false), seg, 10, 10, 5, 64);

        Assert.That(plan, Is.Not.Null);
        Assert.That(plan!.Value.ZDelta, Is.EqualTo(-1));
        Assert.That(plan.Value.SnapLocalY, Is.EqualTo(11));
    }

    [Test]
    public void TryPlanTransition_returns_null_when_perpendicular()
    {
        var dig = new CelestialBodyState();
        dig.SetStairs(10, 10, 5);
        dig.SetDirection(10, 10, 5, 2);
        dig.SetStairs(10, 11, 4);

        var plan = GameSessionStairTransitionPolicy.TryPlanTransition(
            dig, new InputState(false, false, true, false),
            new SegmentAddress(0, 0, 0), 10, 10, 5, 64);
        Assert.That(plan, Is.Null);
    }
}
