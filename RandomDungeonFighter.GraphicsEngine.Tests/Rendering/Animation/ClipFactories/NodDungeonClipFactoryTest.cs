using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class NodDungeonClipFactoryTest
{
    private const float SegmentSeconds = 0.22f;
    private const float NodRad = 28f * (MathF.PI / 180f);

    [Test]
    public void Create_MultiHead_AddsOneTrackPerHead()
    {
        var factory = new NodDungeonClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 3,
            HandCount = 2,
            Grip = GripStyle.None,
            ParticipatingHandSideIndexes = [],
            SwingType = MeleeSwingType.Forward
        };

        var clip = factory.Create(ctx);

        Assert.That(clip.ClipId, Is.EqualTo("nod_dungeon"));
        Assert.That(clip.IsLooping, Is.False);
        Assert.That(clip.Tracks.Count, Is.EqualTo(3));
        var sides = clip.Tracks.Select(t => t.SideIndex).OrderBy(i => i).ToArray();
        Assert.That(sides, Is.EqualTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void Create_NoHeads_ProducesEmptyClip()
    {
        var factory = new NodDungeonClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 0,
            HandCount = 2,
            Grip = GripStyle.None,
            ParticipatingHandSideIndexes = [],
            SwingType = MeleeSwingType.Forward
        };

        var clip = factory.Create(ctx);

        Assert.That(clip.Tracks.Count, Is.EqualTo(0));
    }

    [Test]
    public void SamplePose_AtFirstNodPeak_HasForwardPitchAndNoPlaneRotation()
    {
        var factory = new NodDungeonClipFactory();
        var ctx = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.None,
            ParticipatingHandSideIndexes = [],
            SwingType = MeleeSwingType.Forward
        };

        var clip = factory.Create(ctx);
        var pose = clip.SamplePose(SegmentSeconds);

        Assert.That(pose.TryGetPartPose(BodyPartType.Head, 0, out var part), Is.True);
        Assert.That(part.RotationRadians, Is.EqualTo(0f).Within(0.0001f));
        Assert.That(part.PitchRadians, Is.EqualTo(NodRad).Within(0.0001f));
        Assert.That(part.YawRadians, Is.EqualTo(0f).Within(0.0001f));
    }

    [Test]
    public void HeadsMask_IncludesEachHeadIndex()
    {
        var mask = BodyPartMask.Heads(2);
        Assert.That(mask.Contains(BodyPartType.Head, 0), Is.True);
        Assert.That(mask.Contains(BodyPartType.Head, 1), Is.True);
        Assert.That(mask.Contains(BodyPartType.Torso, 0), Is.False);
    }
}
