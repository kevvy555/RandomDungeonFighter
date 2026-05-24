using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class HitChanceCalculatorTest
{
    [Test]
    public void Compute_WithInjuryAccuracyMultiplier_ReducesHitChance()
    {
        var baseline = HitChanceCalculator.Compute(
            attackerStrength: 20,
            attackerDexterity: 10,
            defenderDexterity: 10,
            bloodStrengthMultiplier: 1.0,
            handlingDemand: 0.0);

        var injured = HitChanceCalculator.Compute(
            attackerStrength: 20,
            attackerDexterity: 10,
            defenderDexterity: 10,
            bloodStrengthMultiplier: 1.0,
            handlingDemand: 0.0,
            injuryAccuracyMultiplier: 0.5,
            injuryStrengthMultiplier: 1.0);

        Assert.Multiple(() =>
        {
            Assert.That(injured, Is.LessThan(baseline));
            Assert.That(injured, Is.GreaterThanOrEqualTo(0.25));
        });
    }

    [Test]
    public void Compute_WithInjuryStrengthMultiplier_ReducesHandlingWhenWeaponHeavy()
    {
        var manageable = HitChanceCalculator.Compute(
            attackerStrength: 10,
            attackerDexterity: 10,
            defenderDexterity: 10,
            bloodStrengthMultiplier: 1.0,
            handlingDemand: 10.0,
            injuryAccuracyMultiplier: 1.0,
            injuryStrengthMultiplier: 1.0);

        var weakGrip = HitChanceCalculator.Compute(
            attackerStrength: 10,
            attackerDexterity: 10,
            defenderDexterity: 10,
            bloodStrengthMultiplier: 1.0,
            handlingDemand: 10.0,
            injuryAccuracyMultiplier: 1.0,
            injuryStrengthMultiplier: 0.5);

        Assert.That(weakGrip, Is.LessThan(manageable));
    }
}
