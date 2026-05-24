using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionDoorPushPolicyTest
{
    [Test]
    public void ComputeSignedPushDistance_positive_when_past_door_plane()
    {
        var signed = GameSessionDoorPushPolicy.ComputeSignedPushDistance(
            playerAbsX: 4.5f, playerAbsY: 5f,
            doorCenterX: 5f, doorCenterY: 5f,
            faceNormalX: 1f, faceNormalY: 0f);
        Assert.That(signed, Is.GreaterThan(0f));
    }

    [Test]
    public void SmoothPushAccumulator_moves_toward_target()
    {
        var next = GameSessionDoorPushPolicy.SmoothPushAccumulator(0f, 1f, deltaSeconds: 0.05f);
        Assert.That(next, Is.GreaterThan(0f).And.LessThan(1f));
    }

    [Test]
    public void ShouldCloseOnRetreat_when_target_below_current_opening()
    {
        Assert.That(
            GameSessionDoorPushPolicy.ShouldCloseOnRetreat(
                targetAngle: 10f, currentAngleDegrees: 20f),
            Is.True);
    }
}
