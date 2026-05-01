using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class SwingClipFactoryTest
{
    private static CreatureAnimationContext OneHandWeaponContext(MeleeSwingType swingType, int weaponSideIndex = 1) => new()
    {
        ArmCount = 2,
        LegCount = 2,
        TailCount = 0,
        WingCount = 0,
        HeadCount = 1,
        HandCount = 2,
        Grip = GripStyle.OneHandMedium,
        ParticipatingHandSideIndexes = new[] { weaponSideIndex },
        SwingType = swingType
    };

    private static bool HasTrack(AnimationClip clip, BodyPartType partType, int sideIndex = 0) =>
        clip.Tracks.Any(t => t.PartType == partType && t.SideIndex == sideIndex);

    [Test]
    public void Create_Forward_IsLongerThanSide_SameGrip_LegacySideClipOnly()
    {
        var prev = CombatVisualParitySettings.UnifySideSwingAnimationWithForward;
        try
        {
            CombatVisualParitySettings.UnifySideSwingAnimationWithForward = false;
            var factory = new SwingClipFactory();
            var forward = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));
            var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));

            Assert.That(forward.DurationSeconds, Is.GreaterThan(side.DurationSeconds));
            float ratio = SwingClipFactory.ForwardDurationMultiplier / SwingClipFactory.SideDurationMultiplier;
            Assert.That(forward.DurationSeconds, Is.EqualTo(side.DurationSeconds * ratio).Within(1e-4f));
        }
        finally
        {
            CombatVisualParitySettings.UnifySideSwingAnimationWithForward = prev;
        }
    }

    [Test]
    public void Create_WhenUnifySideWithForward_SideClipMatchesForwardClipDuration()
    {
        Assert.That(CombatVisualParitySettings.UnifySideSwingAnimationWithForward, Is.True);
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));
        var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));
        Assert.That(side.DurationSeconds, Is.EqualTo(forward.DurationSeconds).Within(1e-4f));
    }

    [Test]
    public void Create_ForwardAndSide_BothHaveTorsoAndHeadTracks()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));
        var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));

        Assert.That(HasTrack(forward, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(forward, BodyPartType.Head, 0), Is.True);
        Assert.That(HasTrack(side, BodyPartType.Torso, 0), Is.True);
        Assert.That(HasTrack(side, BodyPartType.Head, 0), Is.True);
    }

    [Test]
    public void Create_Forward_EventOrderingAndImpactInsideClip()
    {
        var factory = new SwingClipFactory();
        var clip = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));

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
        var clip = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));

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
    public void Create_Forward_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward, weaponSide));
        float impactTime = clip.Events.Single(e => e.EventId == Impact).TimeSeconds;

        var pose = clip.SamplePose(impactTime);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperArm, weaponSide, out var ua), Is.True);

        float motion = MathF.Abs(ua.RotationRadians) + MathF.Abs(ua.PitchRadians);
        Assert.That(motion, Is.GreaterThan(0.08f));
    }

    [Test]
    public void Create_Side_SamplePoseAtImpact_WeaponUpperArmIsEngaged()
    {
        var factory = new SwingClipFactory();
        const int weaponSide = 1;
        var clip = factory.Create(OneHandWeaponContext(MeleeSwingType.Side, weaponSide));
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
        var forward = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));
        var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));

        Assert.DoesNotThrow(() => forward.Validate());
        Assert.DoesNotThrow(() => side.Validate());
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
            SwingType = MeleeSwingType.Forward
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
            SwingType = MeleeSwingType.Side
        };

        var clip = factory.Create(ctx);
        Assert.DoesNotThrow(() => clip.Validate());
        Assert.That(clip.DurationSeconds, Is.GreaterThan(0.25f * SwingClipFactory.SideDurationMultiplier));
    }

    [Test]
    public void Create_ClipIdIncludesSwingShape()
    {
        var factory = new SwingClipFactory();
        var forward = factory.Create(OneHandWeaponContext(MeleeSwingType.Forward));
        var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));

        Assert.That(forward.ClipId, Does.EndWith("_forward"));
        if (CombatVisualParitySettings.UnifySideSwingAnimationWithForward)
            Assert.That(side.ClipId, Is.EqualTo(forward.ClipId), "Side clip delegates to forward for channel parity.");
        else
            Assert.That(side.ClipId, Does.EndWith("_side"));
    }

    [Test]
    public void Create_ClipIdIncludesSwingShape_LegacySideClipIdWhenNotUnified()
    {
        var prev = CombatVisualParitySettings.UnifySideSwingAnimationWithForward;
        try
        {
            CombatVisualParitySettings.UnifySideSwingAnimationWithForward = false;
            var factory = new SwingClipFactory();
            var side = factory.Create(OneHandWeaponContext(MeleeSwingType.Side));
            Assert.That(side.ClipId, Does.EndWith("_side"));
        }
        finally
        {
            CombatVisualParitySettings.UnifySideSwingAnimationWithForward = prev;
        }
    }
}
