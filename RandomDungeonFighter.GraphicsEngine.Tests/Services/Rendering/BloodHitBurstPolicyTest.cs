using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class BloodHitBurstPolicyTest
{
    [Test]
    public void ResolveBurstParameters_DeepWound_ScalesWithDamageRatio()
    {
        var low = BloodHitBurstPolicy.ResolveBurstParameters(WoundSeverity.DeepWound, 0.25);
        var high = BloodHitBurstPolicy.ResolveBurstParameters(WoundSeverity.DeepWound, 2.0);
        Assert.That(high.ParticleCount, Is.GreaterThan(low.ParticleCount));
        Assert.That(high.LifespanSec, Is.EqualTo(low.LifespanSec));
    }

    [Test]
    public void ResolveBurstParameters_Scratch_SmallestBurst()
    {
        var scratch = BloodHitBurstPolicy.ResolveBurstParameters(WoundSeverity.Scratch, 1.0);
        var cut = BloodHitBurstPolicy.ResolveBurstParameters(WoundSeverity.Cut, 1.0);
        Assert.That(scratch.ParticleCount, Is.LessThan(cut.ParticleCount));
    }
}
