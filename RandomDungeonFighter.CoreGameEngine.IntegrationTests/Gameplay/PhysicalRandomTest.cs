using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalRandomTest
{
    [Test]
    public void ExactStateResumesMixedCallsIncludingNegativeRanges()
    {
        var rng=new PhysicalRandom(42);
        for(var i=0;i<100;i++)rng.Next(-9,12);
        var restored=new PhysicalRandom(rng.State);
        for(var i=0;i<100;i++)
        {
            Assert.That(restored.Next(),Is.EqualTo(rng.Next()));
            Assert.That(restored.NextDouble(),Is.EqualTo(rng.NextDouble()));
            Assert.That(restored.Next(-200,300),Is.EqualTo(rng.Next(-200,300)));
        }
        var a=new byte[17];var b=new byte[17];rng.NextBytes(a);restored.NextBytes(b);
        Assert.That(a,Is.EqualTo(b));
        Assert.That(restored.State,Is.EqualTo(rng.State));
    }
}
