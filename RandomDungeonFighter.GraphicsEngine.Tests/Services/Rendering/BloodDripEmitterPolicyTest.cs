using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class BloodDripEmitterPolicyTest
{
    [Test]
    public void ComputeFlowT_IncreasesWithBleedRateAndWounds()
    {
        var low = BloodDripEmitterPolicy.ComputeFlowT(0.01, 0, 0);
        var high = BloodDripEmitterPolicy.ComputeFlowT(0.12, 3, 2);
        Assert.That(high, Is.GreaterThan(low));
        Assert.That(high, Is.LessThanOrEqualTo(1f));
    }

    [Test]
    public void ResolveTuning_MaxFlow_ReachesUpperEmissionBand()
    {
        var tuning = BloodDripEmitterPolicy.ResolveTuning(
            BloodDripEmitterPolicy.MaxExpectedFlowRateLitresPerSec,
            cuts: 5,
            deepWounds: 3,
            spawnSpreadXMin: 1f,
            spawnSpreadXMax: 10f,
            spawnSpreadYMin: 1f,
            spawnSpreadYMax: 10f,
            finishSizeMin: 2f,
            finishSizeMax: 30f);

        Assert.That(tuning.EmissionRate, Is.EqualTo(BloodDripEmitterPolicy.EmissionRateMax).Within(0.01f));
        Assert.That(tuning.Speed, Is.EqualTo(BloodDripEmitterPolicy.SpeedMax).Within(0.01f));
    }
}
