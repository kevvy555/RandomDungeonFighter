using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Combat;

[TestFixture]
public sealed class JointDamageCalculatorTest
{
    [Test]
    public void ComputeHitDamage_heavy_strike_increases_damage()
    {
        var light = JointDamageCalculator.ComputeHitDamage(10, 1, 2, isHeavyStrike: false);
        var heavy = JointDamageCalculator.ComputeHitDamage(10, 1, 2, isHeavyStrike: true);
        Assert.That(heavy, Is.GreaterThan(light));
    }

    [Test]
    public void ComputeStrikeEnergy_mining_scales_with_strength()
    {
        var partId = EntityId.New();
        var derived = new ItemDerivedStats(
            TotalMass: 1,
            CenterOfMassX: 0,
            CenterOfMassY: 0,
            RotationalInertia: 1,
            ComplexityScore: 0,
            HandlingDemand: 0,
            IsMagicDependent: false,
            DamagePotential: 100,
            AttackSpeedFactor: 1,
            EstimatedLifeforceDrainPerHit: 0,
            EstimatedPassiveDrainPerMinute: 0,
            InstabilityRiskIndicator: 0,
            OverallCondition01: 1,
            ConditionLabel: "Good",
            DamagePotentialByPart: new Dictionary<EntityId, PartCombatProfile>
            {
                [partId] = new PartCombatProfile(50, 10, WeaponType.Slashing)
            });

        var tuning = CombatTuning.Default;
        var weak = JointDamageCalculator.ComputeStrikeEnergy(derived, partId, 25, WeaponImpactMode.Mining, tuning);
        var strong = JointDamageCalculator.ComputeStrikeEnergy(derived, partId, 100, WeaponImpactMode.Mining, tuning);

        Assert.That(strong, Is.GreaterThan(weak));
    }

    [Test]
    public void ComputeStrikeEnergy_combat_uses_combat_joint_scale()
    {
        var partId = EntityId.New();
        var derived = new ItemDerivedStats(
            TotalMass: 1,
            CenterOfMassX: 0,
            CenterOfMassY: 0,
            RotationalInertia: 1,
            ComplexityScore: 0,
            HandlingDemand: 0,
            IsMagicDependent: false,
            DamagePotential: 80,
            AttackSpeedFactor: 1,
            EstimatedLifeforceDrainPerHit: 0,
            EstimatedPassiveDrainPerMinute: 0,
            InstabilityRiskIndicator: 0,
            OverallCondition01: 1,
            ConditionLabel: "Good",
            DamagePotentialByPart: null);

        var tuning = new CombatTuning { CombatJointDamageScale = 2.0, MiningJointDamageScale = 0.001 };
        var melee = JointDamageCalculator.ComputeStrikeEnergy(derived, partId, 50, WeaponImpactMode.Melee, tuning);
        var mining = JointDamageCalculator.ComputeStrikeEnergy(derived, partId, 50, WeaponImpactMode.Mining, tuning);

        Assert.That(melee, Is.GreaterThan(mining));
    }
}
