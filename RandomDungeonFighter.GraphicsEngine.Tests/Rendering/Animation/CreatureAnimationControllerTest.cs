using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering.Animation;

[TestFixture]
public sealed class CreatureAnimationControllerTest
{
    private static CreatureAnimationController CreateWalkingController(float speed)
    {
        var ctrl = new CreatureAnimationController();
        ctrl.SetMovementSpeed(speed);
        ctrl.SetMoving(true);
        return ctrl;
    }

    [Test]
    public void SetMovementSpeed_DoubleReference_PoseMatchesDoubleTime()
    {
        var normal = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond);
        var fast = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond * 2f);

        normal.Update(0.5f);
        fast.Update(0.25f);

        var normalPose = normal.GetCurrentPose();
        var fastPose = fast.GetCurrentPose();

        Assert.That(normalPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var nLeg), Is.True);
        Assert.That(fastPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var fLeg), Is.True);

        Assert.That(fLeg.RotationRadians, Is.EqualTo(nLeg.RotationRadians).Within(0.01f),
            "At 2x speed and half the wall-clock time, the pose should match normal speed.");
    }

    [Test]
    public void SetMovementSpeed_HalfReference_PoseMatchesHalfTime()
    {
        var normal = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond);
        var slow = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond * 0.5f);

        normal.Update(0.2f);
        slow.Update(0.4f);

        var normalPose = normal.GetCurrentPose();
        var slowPose = slow.GetCurrentPose();

        Assert.That(normalPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var nLeg), Is.True);
        Assert.That(slowPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var sLeg), Is.True);

        Assert.That(sLeg.RotationRadians, Is.EqualTo(nLeg.RotationRadians).Within(0.01f),
            "At 0.5x speed and double the wall-clock time, the pose should match normal speed.");
    }

    [Test]
    public void SetMovementSpeed_VeryLow_ClampsToMinRatio()
    {
        var verySlowCtrl = CreateWalkingController(0.01f);
        var minCtrl = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond * 0.3f);

        verySlowCtrl.Update(0.3f);
        minCtrl.Update(0.3f);

        var vsPose = verySlowCtrl.GetCurrentPose();
        var minPose = minCtrl.GetCurrentPose();

        Assert.That(vsPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var vsLeg), Is.True);
        Assert.That(minPose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var minLeg), Is.True);

        Assert.That(vsLeg.RotationRadians, Is.EqualTo(minLeg.RotationRadians).Within(0.01f),
            "Extremely low speed should clamp to min playback ratio.");
    }

    [Test]
    public void SetMovementSpeed_Zero_DoesNotChangeRatio()
    {
        var ctrl = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond * 2f);
        ctrl.Update(0.1f);
        var poseBefore = ctrl.GetCurrentPose();
        poseBefore.TryGetPartPose(BodyPartType.UpperLeg, 0, out var legBefore);

        ctrl.SetMovementSpeed(0f);
        ctrl.Update(0.1f);
        var poseAfter = ctrl.GetCurrentPose();
        poseAfter.TryGetPartPose(BodyPartType.UpperLeg, 0, out var legAfter);

        Assert.That(legAfter.RotationRadians, Is.Not.EqualTo(legBefore.RotationRadians).Within(1e-6f),
            "Speed=0 should not freeze or reset ratio; animation should keep advancing.");
    }

    [Test]
    public void SetMovementSpeed_IdleNotAffected()
    {
        var ctrl = new CreatureAnimationController();
        ctrl.SetMovementSpeed(CreatureAnimationController.ReferenceSpeedTilesPerSecond * 3f);
        ctrl.SetMoving(false);

        var idleCtrl = new CreatureAnimationController();
        idleCtrl.SetMoving(false);

        ctrl.Update(0.3f);
        idleCtrl.Update(0.3f);

        var p1 = ctrl.GetCurrentPose();
        var p2 = idleCtrl.GetCurrentPose();

        p1.TryGetPartPose(BodyPartType.Torso, 0, out var t1);
        p2.TryGetPartPose(BodyPartType.Torso, 0, out var t2);

        Assert.That(t1.RotationRadians, Is.EqualTo(t2.RotationRadians).Within(1e-6f),
            "Idle playback should not be affected by movement speed.");
    }
}
