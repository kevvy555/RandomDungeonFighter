using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;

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
}
