using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class BloodHitBurstFactoryTest
{
    [Test]
    public void Create_UnpacksBloodColorIntoStartAndFinishColors()
    {
        const uint bloodColor = 0x11223300;
        var (_, config) = BloodHitBurstFactory.Create(bloodColor, damageRatio: 1.0, WoundSeverity.Cut);

        Assert.Multiple(() =>
        {
            Assert.That(config.StartColor.R, Is.EqualTo(17));
            Assert.That(config.StartColor.G, Is.EqualTo(34));
            Assert.That(config.StartColor.B, Is.EqualTo(51));
            Assert.That(config.StartColor.A, Is.EqualTo(220));
            Assert.That(config.FinishColor.A, Is.Zero);
        });
    }

    [Test]
    public void Create_DeepWound_ProducesMoreParticlesThanScratch()
    {
        var (_, scratch) = BloodHitBurstFactory.Create(0xFF0000FF, 1.0, WoundSeverity.Scratch);
        var (_, deep) = BloodHitBurstFactory.Create(0xFF0000FF, 1.0, WoundSeverity.DeepWound);

        Assert.That(deep.MaxParticles, Is.GreaterThan(scratch.MaxParticles));
        Assert.That(deep.EmissionRate, Is.GreaterThan(scratch.EmissionRate));
    }

    [Test]
    public void Create_HighDamageRatio_IncreasesBurstParticleCount()
    {
        var (_, low) = BloodHitBurstFactory.Create(0xFF0000FF, damageRatio: 0.2, WoundSeverity.Cut);
        var (_, high) = BloodHitBurstFactory.Create(0xFF0000FF, damageRatio: 2.0, WoundSeverity.Cut);

        Assert.That(high.MaxParticles, Is.GreaterThan(low.MaxParticles));
    }

    [Test]
    public void Create_OneShotDuration_IsVeryShort()
    {
        var (_, config) = BloodHitBurstFactory.Create(0xFF0000FF, 1.0, WoundSeverity.Cut);
        Assert.That(config.Duration, Is.EqualTo(0.05f).Within(1e-4f));
    }
}
