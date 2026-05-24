using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat.Pipeline.Steps;

[TestFixture]
public sealed class PipelineStepsTest
{
    private static SpeciesDefinition HumanSpecies => InitialSpeciesData.Human.Definition;

    private static DamagePacket Packet(
        double rawDamage = 10.0,
        WeaponType weaponType = WeaponType.Slashing,
        double strikeIntensity = 1.0,
        double weaponMass = 1.0,
        double weaponContactVolume = 0.0002) => new()
    {
        AttackerId = EntityId.New(),
        RawDamage = rawDamage,
        StrikeIntensity = strikeIntensity,
        WeaponSurfaceHardness = 0.2,
        WeaponType = weaponType,
        WeaponMass = weaponMass,
        WeaponContactVolume = weaponContactVolume
    };

    private static PipelineContext Context(
        CreatureEntity target,
        DamagePacket damage,
        PipelineStepConfig? config = null,
        ItemStorageService? itemStorage = null,
        Random? rng = null) => new()
    {
        Target = target,
        Damage = damage,
        Config = config ?? PipelineStepConfig.CombatDefault,
        Rng = rng ?? new Random(7),
        ItemStorage = itemStorage
    };

    private static CreatureEntity CreatureWithParts(params BodyPartComponent[] parts)
    {
        var creature = new CreatureEntity { SpeciesId = HumanSpecies.SpeciesId, MaxHealth = 100f };
        creature.SetBodyParts(parts);
        return creature;
    }

    private static BodyPartComponent MakeExternalPart(
        BodyPartType partType,
        double width = 0.4,
        double height = 0.5,
        double depth = 0.3)
    {
        return new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            partType,
            width,
            height,
            depth,
            _ => 1000.0);
    }

    private static BodyPartComponent MakeOrgan(BodyPartType organType, BodyPartComponent container)
    {
        var organId = EntityId.New();
        var organ = new BodyPartComponent(
            organId,
            new DefinitionId(organType.ToString()),
            organType,
            0.08,
            0.08,
            0.08,
            _ => 1000.0)
        {
            ParentBodyPartId = container.ComponentId.Value,
            OrganHealth = 1f,
            OrganType = organType.ToString()
        };
        container.ChildOrganIds.Add(organId.Value);
        return organ;
    }

    // ── HitLocationStep ───────────────────────────────────────────────

    [Test]
    public void HitLocationStep_SkipHitLocation_UsesConfiguredTargetPart()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var creature = CreatureWithParts(torso);
        var config = new PipelineStepConfig
        {
            SkipHitLocation = true,
            TargetPart = torso
        };
        var report = new DamageReport();

        new HitLocationStep(new HitLocationService()).Execute(
            Context(creature, Packet(), config), report);

        Assert.That(report.HitBodyPart, Is.SameAs(torso));
    }

    [Test]
    public void HitLocationStep_HappyPath_SelectsEligibleBodyPart()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var hand = MakeExternalPart(BodyPartType.Hand, 0.1, 0.1, 0.1);
        var creature = CreatureWithParts(torso, hand);
        var report = new DamageReport();

        new HitLocationStep(new HitLocationService()).Execute(
            Context(creature, Packet(), rng: new Random(3)), report);

        Assert.That(report.HitBodyPart, Is.Not.Null);
        Assert.That(report.HitBodyPart!.PartType, Is.AnyOf(BodyPartType.Torso, BodyPartType.Hand));
    }

    // ── ArmourResolutionStep ────────────────────────────────────────────

    [Test]
    public void ArmourResolutionStep_SkipArmourResolution_PassesRawDamage()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var report = new DamageReport { HitBodyPart = torso };
        var damage = Packet(rawDamage: 42.0);

        new ArmourResolutionStep(new ArmourResolutionService()).Execute(
            Context(CreatureWithParts(torso), damage,
                new PipelineStepConfig { SkipArmourResolution = true }), report);

        Assert.That(report.DamageAfterArmour, Is.EqualTo(42.0));
        Assert.That(report.ArmourDurabilityDeltas, Is.Empty);
    }

    [Test]
    public void ArmourResolutionStep_NullHitPart_PassesRawDamage()
    {
        var report = new DamageReport { HitBodyPart = null };
        var damage = Packet(rawDamage: 15.0);

        new ArmourResolutionStep(new ArmourResolutionService()).Execute(
            Context(CreatureWithParts(MakeExternalPart(BodyPartType.Torso)), damage), report);

        Assert.That(report.DamageAfterArmour, Is.EqualTo(15.0));
    }

    [Test]
    public void ArmourResolutionStep_WithWornArmour_ReducesDamage()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.5,
            0.3,
            _ => 1000.0);
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = itemPartId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });

        var coverage = new ArmourPartCoverage
        {
            ItemPartId = itemPartId,
            BodyPartId = bodyPartId,
            CoveragePercent = 1f,
            ThicknessAtPart = 4f,
            ArmourVolumeAtPart = 0.2,
            ArmourMassAtPart = 5.0,
            MaterialStructuralStrength = 0.8,
            MaterialDurability = 0.8,
            MaterialDensity = 7800,
            Durability = 100f,
            MaxDurability = 100f
        };

        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("test"), itemId, itemPartId)
        {
            IsWearable = true
        };
        item.Parts[itemPartId] = new ItemPartComponent(
            itemPartId,
            new DefinitionId("part_plate"),
            new DefinitionId("mat_iron"),
            1,
            1,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.1,
            0.1,
            0.05);
        item.ArmourCoverage = new List<ArmourPartCoverage> { coverage };

        var storage = new ItemStorageService();
        storage.StoreItem(item);

        var report = new DamageReport { HitBodyPart = torso };
        var damage = Packet(rawDamage: 30.0, strikeIntensity: 2.0, weaponMass: 2.0);

        new ArmourResolutionStep(new ArmourResolutionService()).Execute(
            Context(CreatureWithParts(torso), damage, itemStorage: storage, rng: new Random(1)),
            report);

        Assert.That(report.DamageAfterArmour, Is.LessThan(30.0).And.GreaterThan(0.0));
        Assert.That(report.ArmourDurabilityDeltas, Has.Count.EqualTo(1));
    }

    // ── WoundStep ───────────────────────────────────────────────────────

    [Test]
    public void WoundStep_NullHitPart_DoesNotChangeReport()
    {
        var report = new DamageReport { HitBodyPart = null, DamageAfterArmour = 20.0 };

        new WoundStep(new WoundService()).Execute(
            Context(CreatureWithParts(MakeExternalPart(BodyPartType.Torso)), Packet()), report);

        Assert.That(report.WoundSeverityResult, Is.EqualTo(WoundSeverity.None));
    }

    [Test]
    public void WoundStep_HappyPath_AppliesWoundSeverity()
    {
        var torso = MakeExternalPart(BodyPartType.Torso, 0.1, 0.1, 0.1);
        var report = new DamageReport
        {
            HitBodyPart = torso,
            DamageAfterArmour = 50.0
        };

        new WoundStep(new WoundService()).Execute(
            Context(CreatureWithParts(torso), Packet()), report);

        Assert.That(report.WoundSeverityResult, Is.EqualTo(WoundSeverity.DeepWound));
        Assert.That(torso.CurrentWound, Is.EqualTo(WoundSeverity.DeepWound));
    }

    // ── TissueDepthStep ─────────────────────────────────────────────────

    [Test]
    public void TissueDepthStep_NullHitPart_LeavesPenetrationNone()
    {
        var report = new DamageReport { HitBodyPart = null };

        new TissueDepthStep(new TissueDepthService()).Execute(
            Context(CreatureWithParts(MakeExternalPart(BodyPartType.Torso)), Packet()), report);

        Assert.That(report.PenetrationDepthResult, Is.EqualTo(PenetrationDepth.None));
    }

    [Test]
    public void TissueDepthStep_DeepWoundPiercing_ReachesAtLeastBone()
    {
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.5,
            0.3,
            _ => 1000.0)
        {
            Tissues = new[] { BodyPartTissue.Skin, BodyPartTissue.Flesh, BodyPartTissue.Bone }
        };
        var report = new DamageReport
        {
            HitBodyPart = torso,
            WoundSeverityResult = WoundSeverity.DeepWound
        };

        new TissueDepthStep(new TissueDepthService()).Execute(
            Context(CreatureWithParts(torso), Packet(weaponType: WeaponType.Piercing)), report);

        Assert.That(report.PenetrationDepthResult, Is.GreaterThanOrEqualTo(PenetrationDepth.Bone));
    }

    // ── WoundDepthStep ────────────────────────────────────────────────

    [Test]
    public void WoundDepthStep_NullHitPart_DoesNotAddOrgans()
    {
        var report = new DamageReport { HitBodyPart = null };

        new WoundDepthStep(new WoundDepthService()).Execute(
            Context(CreatureWithParts(MakeExternalPart(BodyPartType.Torso)), Packet()), report);

        Assert.That(report.OrgansHit, Is.Empty);
    }

    [Test]
    public void WoundDepthStep_HeadSevered_DestroysBrainAndRecordsOrgan()
    {
        var head = MakeExternalPart(BodyPartType.Head);
        var brain = MakeOrgan(BodyPartType.Brain, head);
        var creature = CreatureWithParts(head, brain);
        var report = new DamageReport
        {
            HitBodyPart = head,
            WoundSeverityResult = WoundSeverity.Severed
        };

        new WoundDepthStep(new WoundDepthService()).Execute(
            Context(creature, Packet()), report);

        Assert.That(report.OrgansHit, Has.Count.EqualTo(1));
        Assert.That(report.OrgansHit[0].PartType, Is.EqualTo(BodyPartType.Brain));
        Assert.That(brain.OrganHealth, Is.EqualTo(0f));
    }

    [Test]
    public void WoundDepthStep_BluntOnLeg_DoesNotReachOrgans()
    {
        var leg = MakeExternalPart(BodyPartType.UpperLeg);
        var creature = CreatureWithParts(leg);
        var report = new DamageReport
        {
            HitBodyPart = leg,
            WoundSeverityResult = WoundSeverity.DeepWound
        };

        new WoundDepthStep(new WoundDepthService()).Execute(
            Context(creature, Packet(weaponType: WeaponType.Blunt), rng: new Random(0)), report);

        Assert.That(report.OrgansHit, Is.Empty);
    }

    // ── OrganDamageStep ─────────────────────────────────────────────────

    [Test]
    public void OrganDamageStep_NoOrgansHit_IsNoOp()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var report = new DamageReport
        {
            HitBodyPart = torso,
            DamageAfterArmour = 40.0,
            WoundSeverityResult = WoundSeverity.DeepWound
        };

        new OrganDamageStep().Execute(
            Context(CreatureWithParts(torso), Packet()), report);

        Assert.That(report.OrgansHit, Is.Empty);
    }

    [Test]
    public void OrganDamageStep_HappyPath_ReducesOrganHealth()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var heart = MakeOrgan(BodyPartType.Heart, torso);
        var creature = CreatureWithParts(torso, heart);
        var report = new DamageReport
        {
            HitBodyPart = torso,
            DamageAfterArmour = 80.0,
            WoundSeverityResult = WoundSeverity.DeepWound
        };
        report.OrgansHit.Add(heart);

        new OrganDamageStep().Execute(
            Context(creature, Packet()), report);

        Assert.That(heart.OrganHealth, Is.LessThan(1f).And.GreaterThanOrEqualTo(0f));
    }

    // ── InjuryEffectStep ────────────────────────────────────────────────

    private sealed class FakeInjuryDefService : IInjuryEffectDefinitionService
    {
        private readonly InjuryEffectDefinition? _def;
        public FakeInjuryDefService(InjuryEffectDefinition? def) => _def = def;
        public InjuryEffectDefinition? GetDefinition(string speciesId) => _def;
    }

    [Test]
    public void InjuryEffectStep_PreHitKeys_OnlyReportsNewEffects()
    {
        var hand = MakeExternalPart(BodyPartType.Hand, 0.2, 0.2, 0.2);
        hand.CurrentWound = WoundSeverity.Severed;
        var creature = CreatureWithParts(hand);

        var definition = new InjuryEffectDefinition
        {
            SpeciesId = HumanSpecies.SpeciesId,
            Effects =
            [
                new BodyPartInjuryEffect
                {
                    PartType = BodyPartType.Hand,
                    MinSeverity = WoundSeverity.Severed,
                    AffectedStat = "AttackSpeed",
                    Multiplier = 0.5,
                    Cumulative = false
                }
            ]
        };

        var effect = new InjuryEffect
        {
            SourcePartType = BodyPartType.Hand,
            TriggeringSeverity = WoundSeverity.Severed,
            AffectedStat = "AttackSpeed",
            Multiplier = 0.5
        };
        var preKey = InjuryEffectStep.BuildEffectKey(effect);

        var ctx = Context(creature, Packet());
        ctx.PreHitEffectKeys.Add(preKey);

        var report = new DamageReport { HitBodyPart = hand };

        new InjuryEffectStep(new InjuryEffectService(), new FakeInjuryDefService(definition))
            .Execute(ctx, report);

        Assert.That(report.InjuryEffectsTriggered, Is.Empty);
    }

    [Test]
    public void InjuryEffectStep_HappyPath_ReportsNewlyActiveEffect()
    {
        var hand = MakeExternalPart(BodyPartType.Hand, 0.2, 0.2, 0.2);
        hand.CurrentWound = WoundSeverity.Severed;
        var creature = CreatureWithParts(hand);

        var definition = new InjuryEffectDefinition
        {
            SpeciesId = HumanSpecies.SpeciesId,
            Effects =
            [
                new BodyPartInjuryEffect
                {
                    PartType = BodyPartType.Hand,
                    MinSeverity = WoundSeverity.Severed,
                    AffectedStat = "Strength",
                    Multiplier = 0.6,
                    Cumulative = false
                }
            ]
        };

        var report = new DamageReport { HitBodyPart = hand };

        new InjuryEffectStep(new InjuryEffectService(), new FakeInjuryDefService(definition))
            .Execute(Context(creature, Packet()), report);

        Assert.That(report.InjuryEffectsTriggered, Has.Count.EqualTo(1));
        Assert.That(report.InjuryEffectsTriggered[0].AffectedStat, Is.EqualTo("Strength"));
    }

    // ── CriticalInjuryStep ──────────────────────────────────────────────

    [Test]
    public void CriticalInjuryStep_DestroyedHeart_StartsDeathTimer()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var speciesSvc = new SpeciesDefinitionService(store);

        var torsoId = EntityId.New();
        var torso = new BodyPartComponent(
            torsoId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.6,
            0.3,
            _ => 1000.0);

        var heart = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Heart"),
            BodyPartType.Heart,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 0f,
            OrganType = BodyPartType.Heart.ToString()
        };

        var creature = CreatureWithParts(torso, heart);
        var report = new DamageReport { HitBodyPart = torso };

        new CriticalInjuryStep(new CriticalInjuryService(new DeathTimerService()), speciesSvc)
            .Execute(Context(creature, Packet()), report);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(report.DeathTimersStarted, Has.Count.EqualTo(1));
        Assert.That(report.DeathTimersStarted[0].RemainingGameSeconds, Is.EqualTo(300.0));
    }

    // ── BleedStep ───────────────────────────────────────────────────────

    [Test]
    public void BleedStep_NullHitPart_LeavesBleedRateZero()
    {
        var report = new DamageReport { HitBodyPart = null };
        var ctx = Context(CreatureWithParts(MakeExternalPart(BodyPartType.Torso)), Packet());
        ctx.PreHitPartBleedRate = 0.05;

        new BleedStep().Execute(ctx, report);

        Assert.That(report.BleedRateChange, Is.EqualTo(0.0));
    }

    [Test]
    public void BleedStep_WoundedPart_ReportsBleedDelta()
    {
        var torso = MakeExternalPart(BodyPartType.Torso, 0.2, 0.2, 0.2);
        torso.CutCount = 2;
        var creature = CreatureWithParts(torso);
        var ctx = Context(creature, Packet());
        ctx.PreHitPartBleedRate = 0.0;

        var report = new DamageReport { HitBodyPart = torso };

        new BleedStep().Execute(ctx, report);

        Assert.That(torso.ActiveBleedRate, Is.GreaterThan(0.0));
        Assert.That(report.BleedRateChange, Is.EqualTo(torso.ActiveBleedRate));
    }

    [Test]
    public void BleedStep_NewlyDestroyedOrgan_AddsOrganDestructionBleed()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var heart = MakeOrgan(BodyPartType.Heart, torso);
        heart.OrganHealth = 0f;
        var creature = CreatureWithParts(torso, heart);

        var ctx = Context(creature, Packet());
        ctx.PreHitPartBleedRate = 0.0;

        var report = new DamageReport { HitBodyPart = torso };
        report.OrgansHit.Add(heart);

        new BleedStep().Execute(ctx, report);

        Assert.That(report.BleedRateChange, Is.EqualTo(0.02).Within(1e-9));
    }
}
