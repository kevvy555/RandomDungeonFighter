using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

[TestFixture]
public class WoundServiceTests
{
    private WoundService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new WoundService();

    private static BodyPartComponent MakePart(double mass, double bleedMultiplier = 1.0)
    {
        // Give it dimensions 1×1×1 and density = mass so Mass = 1.0 × 1.0 × 1.0 × mass = mass
        var part = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, width: 1.0, height: 1.0, depth: 1.0,
            densityResolver: _ => mass)
        {
            BleedRateMultiplier = bleedMultiplier
        };
        return part;
    }

    [Test]
    public void ZeroDamage_NoWound()
    {
        var part = MakePart(100.0);
        var result = _sut.ApplyWound(part, 0.0);

        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.None));
        Assert.That(result.Escalated, Is.False);
    }

    [Test]
    public void SmallDamage_Scratch()
    {
        var part = MakePart(100.0);
        // 5% of mass = Scratch (< 10%)
        var result = _sut.ApplyWound(part, 5.0);

        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.Scratch));
    }

    [Test]
    public void MediumDamage_Cut()
    {
        var part = MakePart(100.0);
        // 15% of mass = Cut (10-30%)
        var result = _sut.ApplyWound(part, 15.0);

        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.Cut));
    }

    [Test]
    public void HeavyDamage_DeepWound()
    {
        var part = MakePart(100.0);
        // 50% of mass = DeepWound (> 30%)
        var result = _sut.ApplyWound(part, 50.0);

        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.DeepWound));
    }

    [Test]
    public void MultipleScratches_AccumulateIndependently()
    {
        var part = MakePart(100.0);
        // First hit: Scratch (5% of mass < 10% threshold)
        _sut.ApplyWound(part, 5.0);
        Assert.That(part.ScratchCount, Is.EqualTo(1));
        Assert.That(part.CurrentWound, Is.EqualTo(WoundSeverity.Scratch));

        // Second hit: another independent Scratch — no escalation
        var result = _sut.ApplyWound(part, 5.0);
        Assert.That(part.ScratchCount, Is.EqualTo(2));
        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.Scratch));
        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.Scratch));
        Assert.That(result.Escalated, Is.False);
    }

    [Test]
    public void DeepWound_DoesNotEscalateBeyondMax()
    {
        var part = MakePart(100.0);
        // Start with DeepWound
        _sut.ApplyWound(part, 50.0);
        Assert.That(part.CurrentWound, Is.EqualTo(WoundSeverity.DeepWound));

        // Another hit stays at DeepWound
        var result = _sut.ApplyWound(part, 50.0);
        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.DeepWound));
    }

    [Test]
    public void BleedRate_ReflectsMultiplier()
    {
        var part = MakePart(100.0, bleedMultiplier: 2.0);
        var result = _sut.ApplyWound(part, 15.0); // Cut

        // New model: 1 cut × 0.003 base rate × 2.0 multiplier = 0.006
        Assert.That(result.BleedRate, Is.EqualTo(0.003 * 2.0).Within(1e-10));
    }

    [Test]
    public void SeveringHit_ClassifiesSevered_WithoutSettingIsSevered()
    {
        // Severable part, mass = 1.0, slashing ratio must be >= BaseSeverThreshold (2.0)
        var part = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Foot, width: 1.0, height: 1.0, depth: 1.0,
            densityResolver: _ => 1.0);

        var result = _sut.ApplyWound(part, 2.1, WeaponType.Slashing);

        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.Severed));
        Assert.That(result.NewSeverity, Is.EqualTo(WoundSeverity.Severed));
        Assert.That(part.IsSevered, Is.False);
    }

    [Test]
    public void SeveranceService_ProcessSeverance_SetsIsSevered()
    {
        var equip = new EquipService();
        var sut = new SeveranceService(equip);
        var creature = new CreatureEntity { SpeciesId = "test" };
        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Hand, 0.1, 0.1, 0.1, _ => 500.0);
        creature.SetBodyParts(new[] { arm });

        var report = sut.ProcessSeverance(creature, arm, speciesDefinition: null);

        Assert.That(report, Is.Not.Null);
        Assert.That(arm.IsSevered, Is.True);
    }

    [Test]
    public void SeveranceService_WhenAlreadySevered_ReturnsNull()
    {
        var equip = new EquipService();
        var sut = new SeveranceService(equip);
        var creature = new CreatureEntity { SpeciesId = "test" };
        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Hand, 0.1, 0.1, 0.1, _ => 500.0)
        {
            IsSevered = true
        };
        creature.SetBodyParts(new[] { arm });

        Assert.That(sut.ProcessSeverance(creature, arm, null), Is.Null);
    }

    [Test]
    public void CombatOutcomeProcessor_SeveringReport_RunsSeveranceAndCommitsIsSevered()
    {
        var equip = new EquipService();
        var deathTimers = new DeathTimerService();
        var critical = new CriticalInjuryService(deathTimers);
        var severance = new SeveranceService(equip);
        var processor = new CombatOutcomeProcessor(severance, equip, critical);

        var creature = new CreatureEntity { SpeciesId = "test", MaxHealth = 100f };
        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Hand, 0.1, 0.1, 0.1, _ => 500.0);
        creature.SetBodyParts(new[] { arm });

        var report = new DamageReport
        {
            HitBodyPart = arm,
            WoundSeverityResult = WoundSeverity.Severed,
            DamageAfterArmour = 50.0
        };

        var severanceReport = processor.ProcessOutcome(
            creature, report, CombatSource.FromCreature(EntityId.New(), "Tester"), null);

        Assert.That(severanceReport, Is.Not.Null);
        Assert.That(arm.IsSevered, Is.True);
    }

    [Test]
    public void CriticalInjury_PendingHeadSeverInHit_KillsWithoutIsSevered()
    {
        var deathTimers = new DeathTimerService();
        var sut = new CriticalInjuryService(deathTimers);
        var creature = new CreatureEntity { SpeciesId = "test" };
        var head = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Head, 0.2, 0.2, 0.2, _ => 100.0);
        creature.SetBodyParts(new[] { head });

        var report = new DamageReport
        {
            HitBodyPart = head,
            WoundSeverityResult = WoundSeverity.Severed
        };

        _ = sut.CheckDeathConditions(creature, speciesDef: null, report);

        Assert.That(creature.IsDead, Is.True);
        Assert.That(head.IsSevered, Is.False);
    }
}

[TestFixture]
public class BleedServiceTests
{
    private BleedService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new BleedService();

    private static CreatureEntity MakeCreature()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        Func<DefinitionId, double> resolver = _ => 1000.0;
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, resolver) { BleedRateMultiplier = 1.5 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.UpperLeg, 0.15, 0.5, 0.15, resolver) { BleedRateMultiplier = 2.0 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Head, 0.2, 0.2, 0.2, resolver) { BleedRateMultiplier = 1.0 }
        };
        creature.SetBodyParts(parts);
        return creature;
    }

    [Test]
    public void NoWounds_NoBloodLoss()
    {
        var creature = MakeCreature();
        var result = _sut.Update(creature, 1.0);

        Assert.That(result.BloodLost, Is.EqualTo(0.0));
        Assert.That(result.DeathOccurred, Is.False);
        Assert.That(result.BloodRatio, Is.EqualTo(1.0).Within(1e-10));
    }

    [Test]
    public void WoundedPart_DrainsBlood()
    {
        var creature = MakeCreature();
        // Wound the torso with a single Cut via count
        creature.BodyParts[0].CutCount = 1;
        var expectedRate = 0.003 * 1.5; // 1 cut × 0.003 base × torso multiplier 1.5

        var result = _sut.Update(creature, 1.0);

        Assert.That(result.TotalBleedRate, Is.EqualTo(expectedRate).Within(1e-10));
        Assert.That(result.BloodLost, Is.EqualTo(expectedRate).Within(1e-10));
        Assert.That(result.BloodRatio, Is.LessThan(1.0));
    }

    [Test]
    public void MultipleWounds_StackBleedRates()
    {
        var creature = MakeCreature();
        creature.BodyParts[0].CutCount = 1;        // 1 × 0.003 × 1.5 = 0.0045
        creature.BodyParts[1].DeepWoundCount = 1;   // 1 × 0.015 × 2.0 = 0.03

        var result = _sut.Update(creature, 1.0);
        Assert.That(result.TotalBleedRate, Is.EqualTo(0.0045 + 0.03).Within(1e-10));
    }

    [Test]
    public void BloodDrain_CausesDeathAtZero()
    {
        var creature = MakeCreature();
        // Set blood very low
        creature.Blood.CurrentVolume = 0.001;
        creature.BodyParts[0].CurrentWound = WoundSeverity.DeepWound;

        var result = _sut.Update(creature, 1.0);
        Assert.That(result.DeathOccurred, Is.True);
        Assert.That(creature.IsDead, Is.True);
        Assert.That(creature.IsActive, Is.True);
        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.DeathState.CauseOfDeath, Does.Contain("Blood"));
    }

    [Test]
    public void ZeroDelta_NoDrain()
    {
        var creature = MakeCreature();
        creature.BodyParts[0].CurrentWound = WoundSeverity.DeepWound;

        var result = _sut.Update(creature, 0.0);
        Assert.That(result.BloodLost, Is.EqualTo(0.0));
    }

    [Test]
    public void CreatureWithNoWounds_StaysAlive()
    {
        var creature = MakeCreature();
        // Run many ticks — nothing should happen
        for (var i = 0; i < 100; i++)
            _sut.Update(creature, 1.0);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(creature.Blood.BloodRatio, Is.EqualTo(1.0).Within(1e-10));
    }
}

[TestFixture]
public class HitLocationServiceTests
{
    private HitLocationService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new HitLocationService();

    private static CreatureEntity MakeCreatureWithParts()
    {
        var creature = new CreatureEntity();
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Head, 0.2, 0.2, 0.2),
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3), // largest
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.UpperLeg, 0.15, 0.5, 0.15),
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Finger, 0.01, 0.05, 0.01)
        };
        creature.SetBodyParts(parts);
        return creature;
    }

    [Test]
    public void Random_AlwaysReturnsSomePart()
    {
        var creature = MakeCreatureWithParts();
        var rng = new Random(42);

        for (var i = 0; i < 100; i++)
        {
            var part = _sut.SelectHitTarget(creature, HitZone.Random, rng);
            Assert.That(part, Is.Not.Null);
        }
    }

    [Test]
    public void Upper_OnlyReturnsHeadAreaParts()
    {
        var creature = MakeCreatureWithParts();
        var rng = new Random(42);

        for (var i = 0; i < 50; i++)
        {
            var part = _sut.SelectHitTarget(creature, HitZone.Upper, rng);
            Assert.That(part, Is.Not.Null);
            Assert.That(part!.PartType, Is.EqualTo(BodyPartType.Head));
        }
    }

    [Test]
    public void Lower_OnlyReturnsLowerBodyParts()
    {
        var creature = MakeCreatureWithParts();
        var rng = new Random(42);

        for (var i = 0; i < 50; i++)
        {
            var part = _sut.SelectHitTarget(creature, HitZone.Lower, rng);
            Assert.That(part, Is.Not.Null);
            Assert.That(part!.PartType, Is.EqualTo(BodyPartType.UpperLeg));
        }
    }

    [Test]
    public void Middle_ReturnsMiddleBodyParts()
    {
        var creature = MakeCreatureWithParts();
        var rng = new Random(42);

        for (var i = 0; i < 50; i++)
        {
            var part = _sut.SelectHitTarget(creature, HitZone.Middle, rng);
            Assert.That(part, Is.Not.Null);
            Assert.That(part!.PartType, Is.AnyOf(BodyPartType.Torso, BodyPartType.Finger));
        }
    }

    [Test]
    public void LargerParts_HitMoreOften()
    {
        var creature = MakeCreatureWithParts();
        var rng = new Random(42);
        var hitCounts = new int[creature.BodyParts.Count];

        for (var i = 0; i < 10000; i++)
        {
            var part = _sut.SelectHitTarget(creature, HitZone.Random, rng);
            var idx = -1;
            for (var j = 0; j < creature.BodyParts.Count; j++)
            {
                if (ReferenceEquals(creature.BodyParts[j], part))
                {
                    idx = j;
                    break;
                }
            }
            hitCounts[idx]++;
        }

        // Torso (index 1) should be hit the most due to largest volume
        var torsoHits = hitCounts[1];
        var fingerHits = hitCounts[3]; // smallest
        Assert.That(torsoHits, Is.GreaterThan(fingerHits));
    }

    [Test]
    public void EmptyBodyParts_ReturnsNull()
    {
        var creature = new CreatureEntity();
        var result = _sut.SelectHitTarget(creature, HitZone.Random, new Random(42));
        Assert.That(result, Is.Null);
    }
}

[TestFixture]
public class CreatureBloodHealthTests
{
    [Test]
    public void Health_DerivedFromBloodRatio_WhenBodyPartsExist()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        };
        creature.SetBodyParts(parts);

        Assert.That(creature.Health, Is.EqualTo(100f).Within(0.01f));

        // Drain half the blood
        creature.Blood.CurrentVolume = creature.Blood.TotalVolume / 2.0;
        Assert.That(creature.Health, Is.EqualTo(50f).Within(0.5f));
    }

    [Test]
    public void Health_DirectMode_WhenNoBodyParts()
    {
        var creature = new CreatureEntity { MaxHealth = 100f, Health = 80f };
        Assert.That(creature.Health, Is.EqualTo(80f).Within(0.01f));
    }

    [Test]
    public void BloodSpeedMultiplier_LinearWithBloodRatio()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        };
        creature.SetBodyParts(parts);

        Assert.That(creature.BloodSpeedMultiplier, Is.EqualTo(1.0).Within(1e-10));

        creature.Blood.CurrentVolume = creature.Blood.TotalVolume * 0.5;
        Assert.That(creature.BloodSpeedMultiplier, Is.EqualTo(0.5).Within(1e-10));
    }

    [Test]
    public void BloodStrengthMultiplier_LinearWithBloodRatio()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        };
        creature.SetBodyParts(parts);

        creature.Blood.CurrentVolume = creature.Blood.TotalVolume * 0.25;
        Assert.That(creature.BloodStrengthMultiplier, Is.EqualTo(0.25).Within(1e-10));
    }

    [Test]
    public void WoundService_AppliedToBodyPart_SetsWound()
    {
        var woundService = new WoundService();
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0);

        // Part mass = 0.4 * 0.6 * 0.3 * 1000 = 72.0
        // 50 / 72 ≈ 0.694 > CutThreshold (0.30) → DeepWound
        woundService.ApplyWound(part, 50.0);

        Assert.That(part.CurrentWound, Is.Not.EqualTo(WoundSeverity.None));
        Assert.That(part.DeepWoundCount, Is.EqualTo(1));
    }

    [Test]
    public void ApplyDamage_WithoutBodyParts_DirectHpReduction()
    {
        var creature = new CreatureEntity { MaxHealth = 100f, Health = 100f, Strength = 0.0 };
        creature.ApplyDamage(30.0);

        // Strength=0 → SurfaceHardness=0 → effectiveDamage = 30/(1+0) = 30
        Assert.That(creature.Health, Is.EqualTo(70f).Within(0.01f));
    }

    [Test]
    public void ApplyDamage_WithoutBodyParts_DeathAtZero()
    {
        var creature = new CreatureEntity { MaxHealth = 100f, Health = 50f, Strength = 0.0 };
        creature.ApplyDamage(60.0);

        // Strength=0 → SurfaceHardness=0 → effectiveDamage = 60/(1+0) = 60 > 50 HP → dead
        Assert.That(creature.IsDead, Is.True);
        Assert.That(creature.Health, Is.EqualTo(0f).Within(0.01f));
    }
}
