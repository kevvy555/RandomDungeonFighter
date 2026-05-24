using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class IdleClipFactoryTest
{
    private static CreatureAnimationContext HumanoidContext => new()
    {
        ArmCount = 2,
        LegCount = 2,
        TailCount = 1,
        WingCount = 0,
        HeadCount = 1,
        HandCount = 2,
        Grip = GripStyle.None,
        ParticipatingHandSideIndexes = [],
        AttackId = CoreGameEngine.Combat.Motion.AttackId.Forward
    };

    [Test]
    public void Create_BuildsLoopingIdleClipWithTorsoTrack()
    {
        var clip = new IdleClipFactory().Create(HumanoidContext);
        Assert.Multiple(() =>
        {
            Assert.That(clip.ClipId, Is.EqualTo("idle"));
            Assert.That(clip.IsLooping, Is.True);
            Assert.That(clip.DurationSeconds, Is.EqualTo(2.0).Within(1e-5));
            Assert.That(clip.Tracks.Any(t => t.PartType == BodyPartType.Torso), Is.True);
            Assert.That(clip.Tracks.Count(t => t.PartType == BodyPartType.Head), Is.EqualTo(1));
            Assert.That(clip.Tracks.Count(t => t.PartType == BodyPartType.Tail), Is.EqualTo(1));
        });
    }
}
