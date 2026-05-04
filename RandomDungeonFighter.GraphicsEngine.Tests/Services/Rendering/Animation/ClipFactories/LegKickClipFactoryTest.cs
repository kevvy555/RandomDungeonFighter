using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class LegKickClipFactoryTest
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
    public void Create_InvalidLegSide_Throws()
    {
        var factory = new LegKickClipFactory();
        var ctx = BipedContext with { LegCount = 1 };

        Assert.That(() => factory.Create(ctx, 1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void SamplePose_StartAndEnd_AreNeutral()
    {
        var factory = new LegKickClipFactory();
        var clip = factory.Create(BipedContext, 1);

        foreach (var t in new[] { 0f, LegKickClipFactory.DurationSeconds })
        {
            var pose = clip.SamplePose(t);
            Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 1, out var ul), Is.True);
            Assert.That(ul.RotationRadians, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(ul.PitchRadians, Is.EqualTo(0f).Within(1e-4f));
        }
    }

    [Test]
    public void SamplePose_RightLegHold_HasExtensionPitchAndOutwardAssembly()
    {
        var factory = new LegKickClipFactory();
        var clip = factory.Create(BipedContext, 1);
        var pose = clip.SamplePose(0.28f);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 1, out var ul), Is.True);
        Assert.That(ul.PitchRadians, Is.EqualTo(LegKickClipFactory.ExtensionPitchRad).Within(0.02f));
        Assert.That(ul.RotationRadians, Is.EqualTo(-LegKickClipFactory.AssemblyPlaneRad).Within(0.02f));

        Assert.That(pose.TryGetPartPose(BodyPartType.LowerLeg, 1, out var ll), Is.True);
        Assert.That(ll.PitchRadians, Is.EqualTo(LegKickClipFactory.ExtensionPitchRad).Within(0.02f));
        Assert.That(ll.RotationRadians, Is.EqualTo(0f).Within(1e-4f));

        Assert.That(pose.TryGetPartPose(BodyPartType.Foot, 1, out var ft), Is.True);
        float expectedFootPitch = LegKickClipFactory.ExtensionPitchRad + LegKickClipFactory.FootExtraPitchRad;
        Assert.That(ft.PitchRadians, Is.EqualTo(expectedFootPitch).Within(0.02f));
    }

    [Test]
    public void SamplePose_LeftLegHold_MirrorsAssemblyPlane()
    {
        var factory = new LegKickClipFactory();
        var clip = factory.Create(BipedContext, 0);
        var pose = clip.SamplePose(0.28f);

        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 0, out var ul), Is.True);
        Assert.That(ul.RotationRadians, Is.EqualTo(LegKickClipFactory.AssemblyPlaneRad).Within(0.02f));
    }
}
