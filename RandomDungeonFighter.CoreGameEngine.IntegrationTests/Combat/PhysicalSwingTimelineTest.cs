using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalSwingTimelineTest
{
    [Test]
    public void ImpactOccursOnlyOnceAtMidpoint()
    {
        var swing=new PhysicalSwingTimeline(.25f);
        Assert.That(swing.Advance(.1f),Is.False);
        Assert.That(swing.Advance(.03f),Is.True);
        Assert.That(swing.Advance(.1f),Is.False);
        Assert.That(swing.Advance(.2f),Is.False);
        Assert.That(swing.IsComplete,Is.True);
    }

    [Test]
    public void LongFrameCrossesImpactAndCompletionExactlyOnce()
    {
        var swing=new PhysicalSwingTimeline(.25f);
        Assert.That(swing.Advance(1),Is.True);
        Assert.That(swing.IsComplete,Is.True);
        Assert.That(swing.Advance(1),Is.False);
    }
    [TestCase(GripStyle.OneHandLight)]
    [TestCase(GripStyle.TwoHandHeavy)]
    [TestCase(GripStyle.DualWield)]
    public void TimingMatchesCanonicalClipAndCrossesImpactOnce(GripStyle grip)
    {
        var timing=SwingClipFactory.Timing(grip);
        var clip=new SwingClipFactory().Create(new PortableCreatureAnimationContext
        {
            ArmCount=2,HandCount=2,LegCount=2,HeadCount=1,TailCount=0,WingCount=0,
            Grip=grip,ParticipatingHandSideIndexes=new[]{0,1}
        });
        var impact=clip.Events.Single(e=>e.EventId==AnimationEventId.Impact);
        Assert.That(timing.Duration,Is.EqualTo(clip.DurationSeconds));
        Assert.That(timing.ImpactFraction,Is.EqualTo(impact.TimeSeconds/clip.DurationSeconds).Within(1e-6));
        var timeline=new PhysicalSwingTimeline(timing.Duration,timing.ImpactFraction);
        Assert.That(timeline.Advance(impact.TimeSeconds-.001f),Is.False);
        Assert.That(timeline.Advance(.002f),Is.True);
        Assert.That(timeline.Advance(1),Is.False);
    }

    [Test]
    public void CancelBeforeImpactNeverConsumesItAndIdentityIsUnique()
    {
        var first=new PhysicalSwingTimeline(.4f,.6f);
        var second=new PhysicalSwingTimeline(.4f,.6f);
        Assert.That(first.ActionId,Is.Not.EqualTo(second.ActionId));
        Assert.That(first.Advance(.1f),Is.False);
        first.Cancel();
        Assert.That(first.Advance(1),Is.False);
        Assert.That(first.IsComplete,Is.True);
        Assert.That(first.ImpactConsumed,Is.False);
        Assert.That(second.Advance(1),Is.True);
    }

    [Test]
    public void ZeroElapsedTimeDoesNotMoveOrConsumeImpact()
    {
        var swing=new PhysicalSwingTimeline(.2f,.45f);
        Assert.That(swing.Advance(0),Is.False);
        Assert.That(swing.Progress,Is.Zero);
        Assert.That(swing.Advance(.2f),Is.True);
        Assert.That(swing.Advance(0),Is.False);
    }
    [TestCase(false)]
    [TestCase(true)]
    public void RestoredTimelineCrossesImpactOnlyIfNotAlreadyConsumed(bool consumed)
    {
        var original=new PhysicalSwingTimeline(1,.5f);
        original.Advance(consumed?.75f:.25f);
        var restored=PhysicalSwingTimeline.Restore(original.ActionId,original.Duration,
            original.ImpactFraction,original.Elapsed,original.ImpactConsumed);
        Assert.That(restored.ActionId,Is.EqualTo(original.ActionId));
        Assert.That(restored.Advance(.3f),Is.EqualTo(!consumed));
        Assert.That(restored.Advance(1),Is.False);
    }

    [Test]
    public void ImpossibleImpactStateIsRejected()
    {
        Assert.Throws<InvalidDataException>(()=>PhysicalSwingTimeline.Restore(Guid.NewGuid(),1,.5f,.75f,false));
        Assert.Throws<InvalidDataException>(()=>PhysicalSwingTimeline.Restore(Guid.NewGuid(),1,.5f,.25f,true));
    }
}
