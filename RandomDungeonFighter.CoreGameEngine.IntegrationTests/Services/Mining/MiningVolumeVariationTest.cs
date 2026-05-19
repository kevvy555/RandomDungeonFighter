using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.Mining;

[TestFixture]
public sealed class MiningVolumeVariationTest
{
    [Test]
    public void ApplyJitter_ZeroOrNegativeBase_ReturnsZero()
    {
        var rng = new Random(42);
        Assert.That(MiningVolumeVariation.ApplyJitter(0.0, rng), Is.EqualTo(0.0));
        Assert.That(MiningVolumeVariation.ApplyJitter(-1.0, rng), Is.EqualTo(0.0));
    }

    [Test]
    public void ApplyJitter_StaysWithinEightyPercentVariationOfBase()
    {
        const double baseVolume = 0.001;
        var rng = new Random(12345);
        for (var i = 0; i < 200; i++)
        {
            var jittered = MiningVolumeVariation.ApplyJitter(baseVolume, rng);
            Assert.That(jittered, Is.InRange(baseVolume * MiningVolumeVariation.MinMultiplier, baseVolume * MiningVolumeVariation.MaxMultiplier));
        }
    }

    [Test]
    public void ApplyJitter_MeanIsNearBaseOverManySamples()
    {
        const double baseVolume = 1.0;
        var rng = new Random(99);
        var sum = 0.0;
        const int samples = 10_000;
        for (var i = 0; i < samples; i++)
            sum += MiningVolumeVariation.ApplyJitter(baseVolume, rng);

        var mean = sum / samples;
        Assert.That(mean, Is.EqualTo(baseVolume).Within(0.05));
    }

    [Test]
    public void ApplyJitter_NullRandom_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => MiningVolumeVariation.ApplyJitter(1.0, null!));
    }
}
