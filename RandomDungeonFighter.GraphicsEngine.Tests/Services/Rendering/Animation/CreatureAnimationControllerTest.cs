using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation;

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

    // ── Stride-synced walk properties ────────────────────────────────────

    [Test]
    public void WalkCyclePhase_Walking_ReturnsBetweenZeroAndOne()
    {
        var ctrl = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond);

        for (int i = 0; i < 20; i++)
        {
            ctrl.Update(0.07f);
            var phase = ctrl.WalkCyclePhase;
            Assert.That(phase, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f),
                $"Phase should be in [0,1) at step {i}");
        }
    }

    [Test]
    public void WalkCyclePhase_Idle_ReturnsZero()
    {
        var ctrl = new CreatureAnimationController();
        ctrl.SetMoving(false);
        ctrl.Update(0.5f);

        Assert.That(ctrl.WalkCyclePhase, Is.EqualTo(0f));
    }

    [Test]
    public void StrideSpeedMultiplier_Walking_OscillatesAroundOne()
    {
        var ctrl = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond);

        float min = float.MaxValue;
        float max = float.MinValue;

        for (int i = 0; i < 100; i++)
        {
            ctrl.Update(0.01f);
            var m = ctrl.StrideSpeedMultiplier;
            if (m < min) min = m;
            if (m > max) max = m;
        }

        Assert.That(min, Is.LessThan(1f), "Stride multiplier should dip below 1.0");
        Assert.That(max, Is.GreaterThan(1f), "Stride multiplier should rise above 1.0");
        Assert.That(min, Is.GreaterThan(0.8f), "Stride multiplier should not drop too low");
        Assert.That(max, Is.LessThan(1.2f), "Stride multiplier should not rise too high");
    }

    [Test]
    public void StrideSpeedMultiplier_Idle_ReturnsOne()
    {
        var ctrl = new CreatureAnimationController();
        ctrl.SetMoving(false);
        ctrl.Update(0.5f);

        Assert.That(ctrl.StrideSpeedMultiplier, Is.EqualTo(1f));
    }

    [Test]
    public void WalkBobScale_Walking_OscillatesAroundOne()
    {
        var ctrl = CreateWalkingController(CreatureAnimationController.ReferenceSpeedTilesPerSecond);

        float min = float.MaxValue;
        float max = float.MinValue;

        for (int i = 0; i < 100; i++)
        {
            ctrl.Update(0.01f);
            var s = ctrl.WalkBobScale;
            if (s < min) min = s;
            if (s > max) max = s;
        }

        Assert.That(min, Is.LessThan(1f), "Bob scale should dip below 1.0");
        Assert.That(max, Is.GreaterThan(1f), "Bob scale should rise above 1.0");
        Assert.That(min, Is.GreaterThan(0.97f), "Bob scale should be subtle");
        Assert.That(max, Is.LessThan(1.03f), "Bob scale should be subtle");
    }

    [Test]
    public void WalkBobScale_Idle_ReturnsOne()
    {
        var ctrl = new CreatureAnimationController();
        ctrl.SetMoving(false);
        ctrl.Update(0.5f);

        Assert.That(ctrl.WalkBobScale, Is.EqualTo(1f));
    }

    [Test]
    public void ParticipatingHandSideIndexes_AfterUpdateGrip_ReturnsSameList()
    {
        var ctrl = new CreatureAnimationController();
        var indexes = new[] { 1, 2 };
        var grip = new GripAssessment
        {
            Style = GripStyle.DualWield,
            ParticipatingHandSideIndexes = indexes,
            DominantParticipatingHandSideIndex = 2
        };
        ctrl.UpdateGrip(grip);

        Assert.That(ctrl.ParticipatingHandSideIndexes, Is.SameAs(indexes));
    }

    [Test]
    public void DominantParticipatingHandSideIndex_AfterUpdateGrip_ReturnsGripDominantIndex()
    {
        var ctrl = new CreatureAnimationController();
        var grip = new GripAssessment
        {
            Style = GripStyle.TwoHandHeavy,
            ParticipatingHandSideIndexes = new[] { 0, 1 },
            DominantParticipatingHandSideIndex = 1
        };

        ctrl.UpdateGrip(grip);

        Assert.That(ctrl.DominantParticipatingHandSideIndex, Is.EqualTo(1));
    }
}
