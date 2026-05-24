using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class BloodDripEmitterFactoryTest
{
    [Test]
    public void Create_UnpacksBloodColorAndAlignsAngleToFlow()
    {
        const uint bloodColor = 0xFF804020;
        var (emitter, config) = BloodDripEmitterFactory.Create(
            bloodColor, flowDirX: 0f, flowDirY: 1f, initialFlowRateLitresPerSec: 0.05);

        Assert.Multiple(() =>
        {
            Assert.That(config.StartColor.R, Is.EqualTo(255));
            Assert.That(config.StartColor.G, Is.EqualTo(128));
            Assert.That(config.StartColor.B, Is.EqualTo(64));
            Assert.That(config.StartColor.A, Is.EqualTo(200));
            Assert.That(config.FinishColor.A, Is.Zero);
            Assert.That(config.Angle, Is.EqualTo(90f).Within(0.01f));
            Assert.That(emitter.CollisionConfig.Enabled, Is.True);
        });
    }

    [Test]
    public void UpdateDrainRate_HigherFlow_IncreasesEmissionRate()
    {
        var (_, config) = BloodDripEmitterFactory.Create(
            0xFF0000FF, 1f, 0f, initialFlowRateLitresPerSec: 0.01);
        var lowRate = config.EmissionRate;

        BloodDripEmitterFactory.UpdateDrainRate(config, flowRateLitresPerSec: 0.5);

        Assert.That(config.EmissionRate, Is.GreaterThan(lowRate));
    }

    [Test]
    public void CreateForWounds_UsesLighterGravityThanSeveredLimbDrips()
    {
        var (_, limbConfig) = BloodDripEmitterFactory.Create(
            0xFF0000FF, 1f, 0f, initialFlowRateLitresPerSec: 0.05);
        var (_, woundConfig) = BloodDripEmitterFactory.CreateForWounds(
            0xFF0000FF, 1f, 0f, bleedRateLitresPerSec: 0.05, cutCount: 2, deepWoundCount: 1);

        Assert.That(woundConfig.Gravity.Y, Is.LessThan(limbConfig.Gravity.Y));
    }

    [Test]
    public void UpdateForWounds_MoreWounds_IncreaseEmissionRate()
    {
        var (_, config) = BloodDripEmitterFactory.CreateForWounds(
            0xFF0000FF, 1f, 0f, bleedRateLitresPerSec: 0.02, cutCount: 0, deepWoundCount: 0);
        var baseline = config.EmissionRate;

        BloodDripEmitterFactory.UpdateForWounds(config, bleedRateLitresPerSec: 0.02, cutCount: 4, deepWoundCount: 2);

        Assert.That(config.EmissionRate, Is.GreaterThan(baseline));
    }
}
