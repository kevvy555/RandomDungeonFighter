using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class WalkClipFactoryTest
{
    private static CreatureAnimationContext BipedContext => new()
    {
        ArmCount = 2,
        LegCount = 2,
        TailCount = 0,
        WingCount = 0,
        HeadCount = 1,
        HandCount = 2,
        Grip = GripStyle.None,
        ParticipatingHandSideIndexes = [],
        AttackId = AttackId.Forward
    };

    [Test]
    public void Create_HasFootstepsAtStepBoundaries()
    {
        var factory = new WalkClipFactory();
        var clip = factory.Create(BipedContext);

        Assert.That(clip.DurationSeconds, Is.EqualTo(WalkClipFactory.FullCycleDuration));
        var footTimes = clip.Events.Where(e => e.EventId == Footstep).Select(e => e.TimeSeconds).OrderBy(t => t).ToArray();
        Assert.That(footTimes, Is.EqualTo(new[] { 0f, WalkClipFactory.StepDuration }).Within(1e-5f));
    }

    [Test]
    public void SamplePose_Biped_ArmsCounterOscillateLegs()
    {
        var factory = new WalkClipFactory();
        var clip = factory.Create(BipedContext);
        int neg = 0, pos = 0;
        const int steps = 120;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps * WalkClipFactory.FullCycleDuration;
            var pose = clip.SamplePose(t);
            Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var l0), Is.True);
            Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 1, out var l1), Is.True);
            Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 0, out var a0), Is.True);
            Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, 1, out var a1), Is.True);

            float legDiff = l0.RotationRadians - l1.RotationRadians;
            float armDiff = a0.RotationRadians - a1.RotationRadians;
            float product = legDiff * armDiff;
            if (product < -1e-8f) neg++;
            if (product > 1e-8f) pos++;
        }

        Assert.That(neg, Is.GreaterThan(steps / 4), "Leg and arm differential should oppose for most of the cycle.");
        Assert.That(pos, Is.LessThan(steps / 8), "Leg and arm differential should rarely move in the same direction.");
    }

    [Test]
    public void SamplePose_LowerArmPeakWithinUpperPlusEightDegrees()
    {
        var factory = new WalkClipFactory();
        var clip = factory.Create(BipedContext);
        float maxUpper = 0f, maxLower = 0f;
        const int steps = 200;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps * WalkClipFactory.FullCycleDuration;
            var pose = clip.SamplePose(t);
            for (int side = 0; side < 2; side++)
            {
                if (pose.TryGetPartPose(BodyPartType.UpperArm, side, out var ua))
                    maxUpper = MathF.Max(maxUpper, MathF.Abs(ua.RotationRadians));
                if (pose.TryGetPartPose(BodyPartType.LowerArm, side, out var la))
                    maxLower = MathF.Max(maxLower, MathF.Abs(la.RotationRadians));
            }
        }

        float eightDeg = 8f * (MathF.PI / 180f);
        Assert.That(maxLower, Is.LessThanOrEqualTo(maxUpper + eightDeg + 0.04f));
    }

    [Test]
    public void SamplePose_TorsoRollCrossesZeroWithSmallMagnitude()
    {
        var factory = new WalkClipFactory();
        var clip = factory.Create(BipedContext);
        float minR = float.MaxValue, maxR = float.MinValue;
        const int steps = 200;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps * WalkClipFactory.FullCycleDuration;
            var pose = clip.SamplePose(t);
            Assert.That(pose.TryGetPartPose(BodyPartType.Torso, 0, out var torso), Is.True);
            minR = MathF.Min(minR, torso.RollRadians);
            maxR = MathF.Max(maxR, torso.RollRadians);
        }

        Assert.That(minR, Is.LessThan(-1e-4f));
        Assert.That(maxR, Is.GreaterThan(1e-4f));
        float maxMag = MathF.Max(MathF.Abs(minR), MathF.Abs(maxR));
        Assert.That(maxMag, Is.LessThan(5f * (MathF.PI / 180f)));
    }

    [Test]
    public void Create_Quadruped_DoesNotThrow()
    {
        var factory = new WalkClipFactory();
        var ctx = BipedContext with { LegCount = 4, ArmCount = 2 };
        Assert.DoesNotThrow(() => factory.Create(ctx));
    }
}
