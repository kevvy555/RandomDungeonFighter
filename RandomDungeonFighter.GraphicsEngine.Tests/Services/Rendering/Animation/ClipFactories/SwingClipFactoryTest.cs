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
public sealed class SwingClipFactoryTest
{
    private static CreatureAnimationContext OneHandWeaponContext(AttackId attackId, int weaponSideIndex = 1) => new()
    {
        ArmCount = 2,
        LegCount = 2,
        TailCount = 0,
        WingCount = 0,
        HeadCount = 1,
        HandCount = 2,
        Grip = GripStyle.OneHandMedium,
        ParticipatingHandSideIndexes = new[] { weaponSideIndex },
        AttackId = attackId
    };

    private static bool HasTrack(AnimationClip clip, BodyPartType partType, int sideIndex = 0) =>
        clip.Tracks.Any(t => t.PartType == partType && t.SideIndex == sideIndex);

    [Test]
    public void Create_Forward_IsLongerThanSide_SameGrip()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(AttackId.Forward));
        var side = factory.Create(OneHandWeaponContext(AttackId.Side));

        Assert.That(forward.DurationSeconds, Is.GreaterThan(side.DurationSeconds));
        float ratio = SwingClipFactory.ForwardDurationMultiplier / SwingClipFactory.SideDurationMultiplier;
        Assert.That(forward.DurationSeconds, Is.EqualTo(side.DurationSeconds * ratio).Within(1e-4f));
    }

    [Test]
    public void Create_Whirl_IsLongerThanForward_SameGrip()
    {
        var factory = new SwingClipFactory();
        var whirl = factory.Create(OneHandWeaponContext(AttackId.Whirl));
        var forward = factory.Create(OneHandWeaponContext(AttackId.Forward));

        Assert.That(whirl.DurationSeconds, Is.GreaterThan(forward.DurationSeconds));
        float ratio = SwingClipFactory.WhirlDurationMultiplier / SwingClipFactory.ForwardDurationMultiplier;
        Assert.That(whirl.DurationSeconds, Is.EqualTo(forward.DurationSeconds * ratio).Within(1e-4f));
    }

    [Test]
    public void Create_Whirl_DurationMatchesCoreSwingMotionDuration()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.Whirl));
        var expected = SwingMotionDuration.ComputeTotalSeconds(AttackId.Whirl, 1, false);
        Assert.That(clip.DurationSeconds, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void Create_ForwardAndSide_BothHaveTorsoAndHeadTracks()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(AttackId.Forward));
        var side = factory.Create(OneHandWeaponContext(AttackId.Side));
        var whirl = factory.Create(OneHandWeaponContext(AttackId.Whirl));

        Assert.That(HasTrack(forward, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(forward, BodyPartType.Head, 0), Is.True);
        Assert.That(HasTrack(side, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(side, BodyPartType.Head, 0), Is.True);
        Assert.That(HasTrack(whirl, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(whirl, BodyPartType.Head, 0), Is.True);
    }

    [Test]
    public void Create_Forward_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.Forward));

        float swingStart = clip.Events.Single(e => e.EventId == SwingStart).TimeSeconds;
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        float swingEnd = clip.Events.Single(e => e.EventId == SwingEnd).TimeSeconds;

        Assert.That(swingStart, Is.EqualTo(0f));
        Assert.That(impact, Is.GreaterThan(swingStart));
        Assert.That(impact, Is.LessThan(swingEnd));
        Assert.That(swingEnd, Is.EqualTo(clip.DurationSeconds));
        Assert.That(impact, Is.GreaterThan(0f).And.LessThan(clip.DurationSeconds));
    }

    [Test]
    public void Create_Side_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.Side));

        float swingStart = clip.Events.Single(e => e.EventId == SwingStart).TimeSeconds;
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        float swingEnd = clip.Events.Single(e => e.EventId == SwingEnd).TimeSeconds;

        Assert.That(swingStart, Is.EqualTo(0f));
        Assert.That(impact, Is.GreaterThan(swingStart));
        Assert.That(impact, Is.LessThan(swingEnd));
        Assert.That(swingEnd, Is.EqualTo(clip.DurationSeconds));
        Assert.That(impact, Is.GreaterThan(0f).And.LessThan(clip.DurationSeconds));
    }

    [Test]
    public void Create_Whirl_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.Whirl));

        float swingStart = clip.Events.Single(e => e.EventId == SwingStart).TimeSeconds;
        float extendEnd = clip.Events.Single(e => e.EventId == WhirlExtendEnd).TimeSeconds;
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        float spinEnd = clip.Events.Single(e => e.EventId == WhirlSpinEnd).TimeSeconds;
        float swingEnd = clip.Events.Single(e => e.EventId == SwingEnd).TimeSeconds;

        Assert.That(swingStart, Is.EqualTo(0f));
        Assert.That(extendEnd, Is.LessThan(spinEnd));
        Assert.That(impact, Is.EqualTo(clip.DurationSeconds * SwingClipFactory.WhirlImpactPhase01).Within(1e-4f));
        Assert.That(impact, Is.GreaterThan(extendEnd));
        Assert.That(impact, Is.LessThan(spinEnd));
        Assert.That(spinEnd, Is.LessThan(swingEnd));
        Assert.That(swingEnd, Is.EqualTo(clip.DurationSeconds));
    }

    [Test]
    public void Create_Forward_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.Forward, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.08f));
    }

    [Test]
    public void Create_Side_WeaponUpperArmPlaneRotationSpansAtLeastHalfCircle()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.Side, weaponSide));
        var track = clip.Tracks.First(t => t.PartType == BodyPartType.UpperArm && t.SideIndex == weaponSide);

        float minR = float.MaxValue;
        float maxR = float.MinValue;
        for (var i = 0; i <= 48; i++)
        {
            var k = track.Evaluate(i / 48f * clip.DurationSeconds);
            minR = MathF.Min(minR, k.PlaneRotationRadians);
            maxR = MathF.Max(maxR, k.PlaneRotationRadians);
        }

        Assert.That(maxR - minR, Is.GreaterThanOrEqualTo(MathF.PI * 0.88f));
    }

    [Test]
    public void Create_Side_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.Side, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.08f));
    }

    [Test]
    public void Create_Whirl_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.Whirl, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.08f));
    }

    [Test]
    public void Create_ForwardAndSide_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(AttackId.Forward));
        var side = factory.Create(OneHandWeaponContext(AttackId.Side));
        var whirl = factory.Create(OneHandWeaponContext(AttackId.Whirl));

        Assert.DoesNotThrow(() => forward.Validate());
        Assert.DoesNotThrow(() => side.Validate());
        Assert.DoesNotThrow(() => whirl.Validate());
    }

    [Test]
    public void Create_Forward_DualWield_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.DualWield,
            ParticipatingHandSideIndexes = new[] { 0, 1 },
            AttackId = AttackId.Forward
        };

        var clip = factory.Create(ctx);
        Assert.DoesNotThrow(() => clip.Validate());
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0.25f * SwingClipFactory.ForwardDurationMultiplier));
    }

    [Test]
    public void Create_Side_DualWield_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.DualWield,
            ParticipatingHandSideIndexes = new[] { 0, 1 },
            AttackId = AttackId.Side
        };

        var clip = factory.Create(ctx);
        Assert.DoesNotThrow(() => clip.Validate());
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0.25f * SwingClipFactory.SideDurationMultiplier));
    }

    [Test]
    public void Create_ClipIdIncludesSwingShape()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(AttackId.Forward));
        var side = factory.Create(OneHandWeaponContext(AttackId.Side));
        var whirl = factory.Create(OneHandWeaponContext(AttackId.Whirl));

        Assert.That(forward.ClipId, Does.EndWith("_forward"));
        Assert.That(side.ClipId, Does.EndWith("_side"));
        Assert.That(whirl.ClipId, Does.EndWith("_whirl"));
    }

    // ── Mining Angled ──────────────────────────────────────────────────────────────

    [Test]
    public void Create_MiningAngled_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        Assert.DoesNotThrow(() => clip.Validate());
    }

    [Test]
    public void Create_MiningAngled_HasExpectedDuration()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        // Duration must be positive and scaled by MiningAngledDurationMultiplier.
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0f));
        float expected = SwingClipFactory.GetProfileDuration(GripStyle.OneHandMedium)
            * SwingClipFactory.MiningAngledDurationMultiplier
            * SwingClipFactory.MiningPresentationDurationScale;
        Assert.That(clip.DurationSeconds, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void Create_MiningAngled_HasTorsoAndHeadTracks()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        Assert.That(HasTrack(clip, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(clip, BodyPartType.Head, 0), Is.True);
    }

    [Test]
    public void Create_MiningAngled_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));

        float swingStart = clip.Events.Single(e => e.EventId == SwingStart).TimeSeconds;
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        float swingEnd = clip.Events.Single(e => e.EventId == SwingEnd).TimeSeconds;

        Assert.That(swingStart, Is.EqualTo(0f));
        Assert.That(impact, Is.GreaterThan(swingStart));
        Assert.That(impact, Is.LessThan(swingEnd));
        Assert.That(swingEnd, Is.EqualTo(clip.DurationSeconds));
    }

    [Test]
    public void Create_MiningAngled_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.05f), "Upper arm should be engaged at impact time for angled mining swing.");
    }

    [Test]
    public void Create_MiningAngled_ImpactPhaseMatchesConstant()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        var baseProfile = SwingClipFactory.GetProfileDuration(GripStyle.OneHandMedium);
        float baseDuration = baseProfile * SwingClipFactory.MiningAngledDurationMultiplier * SwingClipFactory.MiningPresentationDurationScale;
        float expectedImpact = baseDuration * SwingClipFactory.MiningAngledImpactPhase;
        Assert.That(impact, Is.EqualTo(expectedImpact).Within(1e-4f));
    }

    [Test]
    public void Create_MiningAngled_ClipIdEndsWithMiningAngled()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        Assert.That(clip.ClipId, Does.EndWith("_mining_angled"));
    }

    [Test]
    public void Create_MiningAngled_DualWield_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.DualWield,
            ParticipatingHandSideIndexes = new[] { 0, 1 },
            AttackId = AttackId.MiningAngled
        };
        var clip = factory.Create(ctx);
        Assert.DoesNotThrow(() => clip.Validate());
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0.25f * SwingClipFactory.MiningAngledDurationMultiplier));
    }

    // ── Mining Overhead ────────────────────────────────────────────────────────────

    [Test]
    public void Create_MiningOverhead_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        Assert.DoesNotThrow(() => clip.Validate());
    }

    [Test]
    public void Create_MiningOverhead_HasExpectedDuration()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0f));
        float expected = SwingClipFactory.GetProfileDuration(GripStyle.OneHandMedium)
            * SwingClipFactory.MiningOverheadDurationMultiplier
            * SwingClipFactory.MiningPresentationDurationScale;
        Assert.That(clip.DurationSeconds, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void Create_MiningOverhead_HasTorsoAndHeadTracks()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        Assert.That(HasTrack(clip, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(clip, BodyPartType.Head, 0), Is.True);
    }

    [Test]
    public void Create_MiningOverhead_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));

        float swingStart = clip.Events.Single(e => e.EventId == SwingStart).TimeSeconds;
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        float swingEnd = clip.Events.Single(e => e.EventId == SwingEnd).TimeSeconds;

        Assert.That(swingStart, Is.EqualTo(0f));
        Assert.That(impact, Is.GreaterThan(swingStart));
        Assert.That(impact, Is.LessThan(swingEnd));
        Assert.That(swingEnd, Is.EqualTo(clip.DurationSeconds));
    }

    [Test]
    public void Create_MiningOverhead_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.05f), "Upper arm should be engaged at impact time for overhead mining swing.");
    }

    [Test]
    public void Create_MiningOverhead_ImpactPhaseMatchesConstant()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        float impact = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;
        var baseProfile = SwingClipFactory.GetProfileDuration(GripStyle.OneHandMedium);
        float baseDuration = baseProfile * SwingClipFactory.MiningOverheadDurationMultiplier * SwingClipFactory.MiningPresentationDurationScale;
        float expectedImpact = baseDuration * SwingClipFactory.MiningOverheadImpactPhase;
        Assert.That(impact, Is.EqualTo(expectedImpact).Within(1e-4f));
    }

    [Test]
    public void GetMiningSwingDurationSeconds_MatchesClipDuration()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        float helper = SwingClipFactory.GetMiningSwingDurationSeconds(GripStyle.OneHandMedium, AttackId.MiningAngled);
        Assert.That(helper, Is.EqualTo(clip.DurationSeconds).Within(1e-4f));
    }

    [Test]
    public void Create_MiningOverhead_ClipIdEndsWithMiningOverhead()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        Assert.That(clip.ClipId, Does.EndWith("_mining_overhead"));
    }

    [Test]
    public void Create_MiningOverhead_DualWield_ValidateWithoutThrowing()
    {
        var factory = new SwingClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.DualWield,
            ParticipatingHandSideIndexes = new[] { 0, 1 },
            AttackId = AttackId.MiningOverhead
        };
        var clip = factory.Create(ctx);
        Assert.DoesNotThrow(() => clip.Validate());
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0.25f * SwingClipFactory.MiningOverheadDurationMultiplier));
    }

    [Test]
    public void Create_MiningOverhead_IsLongerThanMiningAngled()
    {
        var factory = new SwingClipFactory();
        var angled = factory.Create(OneHandWeaponContext(AttackId.MiningAngled));
        var overhead = factory.Create(OneHandWeaponContext(AttackId.MiningOverhead));
        Assert.That(overhead.DurationSeconds, Is.GreaterThan(angled.DurationSeconds),
            "Overhead mining swing should take longer than angled — it has a deeper wind-up.");
    }
}
