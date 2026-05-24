using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionInputMovementPolicyTest
{
    [Test]
    public void ComputeJumpDirection_up_only_aligns_with_facing_zero()
    {
        var (dx, dy) = GameSessionInputMovementPolicy.ComputeJumpDirection(
            new InputState(true, false, false, false), 0f);
        Assert.That(dx, Is.EqualTo(0f).Within(1e-4));
        Assert.That(dy, Is.EqualTo(-1f).Within(1e-4));
    }

    [Test]
    public void ComputeJumpDuration_scales_with_strength()
    {
        var low = GameSessionInputMovementPolicy.ComputeJumpDuration(5, 2f, 0.1f, 4f, 2f);
        var high = GameSessionInputMovementPolicy.ComputeJumpDuration(20, 2f, 0.1f, 4f, 2f);
        Assert.That(high, Is.GreaterThan(low));
    }

    [Test]
    public void ComputeStridedSpeed_zero_when_not_moving()
    {
        var speed = GameSessionInputMovementPolicy.ComputeStridedSpeed(4f, 1f, 1f, 1f, 1f, isMoving: false);
        Assert.That(speed, Is.EqualTo(0f));
    }

    [Test]
    public void IsMovementInputActive_detects_cardinals()
    {
        Assert.That(GameSessionInputMovementPolicy.IsMovementInputActive(
            new InputState(false, false, false, false, StrafeRight: true)), Is.True);
        Assert.That(GameSessionInputMovementPolicy.IsMovementInputActive(InputState.None), Is.False);
    }
}
