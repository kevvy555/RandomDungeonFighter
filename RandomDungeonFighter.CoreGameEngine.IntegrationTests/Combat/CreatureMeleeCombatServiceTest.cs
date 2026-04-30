using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

/// <summary>Minimal store for combat stack tests (flesh density only).</summary>
file sealed class MeleeTestDefinitionStore : IDefinitionStore
{
    private const double FleshDensity = 985.0;

    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits => throw new NotImplementedException();

    public MaterialDef GetMaterial(DefinitionId id) =>
        TryGetMaterial(id, out var mat) ? mat : throw new KeyNotFoundException(id.Value);

    public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
    {
        if (id.Value == "mat_flesh")
        {
            material = new MaterialDef(
                Id: id,
                DisplayName: "Flesh",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: FleshDensity,
                    StructuralStrength: 1.0,
                    Durability: 1.0,
                    Flexibility: 0.8,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 1.0,
                    InherentEssence: 0.0));
            return true;
        }
        material = default!;
        return false;
    }

    public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
    public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
    public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
    public bool TryGetPart(DefinitionId id, out PartDef part) { part = default!; return false; }
    public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
    public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
    public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
    public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
    public IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
    public IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();
    public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotImplementedException();
    public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
}

[TestFixture]
public sealed class CreatureMeleeCombatServiceTest
{
    [Test]
    public void ScaleWeaponAttackForInjury_scales_raw_damage_and_strike_intensity()
    {
        var attack = new AttackDefinition
        {
            RawDamage = 10.0,
            StrikeIntensity = 20.0,
            WeaponSurfaceHardness = 1.0,
            WeaponType = WeaponType.Blunt,
            WeaponMass = 1.0,
            WeaponContactVolume = 0.001
        };
        var derived = new ItemDerivedStats(
            TotalMass: 1.0,
            CenterOfMassX: 0,
            CenterOfMassY: 0,
            RotationalInertia: 1.0,
            ComplexityScore: 1,
            HandlingDemand: 0.0,
            IsMagicDependent: false,
            DamagePotential: 10.0,
            AttackSpeedFactor: 1.0,
            EstimatedLifeforceDrainPerHit: 0.0,
            EstimatedPassiveDrainPerMinute: 0.0,
            InstabilityRiskIndicator: 0,
            OverallCondition01: 1.0,
            ConditionLabel: "ok",
            WeaponReachTiles: 2.0);
        var car = new CombatAttackResult(attack, EntityId.New(), derived, EntityId.New());

        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(car, 0.5);

        Assert.That(scaled, Is.Not.Null);
        Assert.That(scaled!.Attack.RawDamage, Is.EqualTo(5.0));
        Assert.That(scaled.Attack.StrikeIntensity, Is.EqualTo(10.0));
    }

    [Test]
    public void ResolvePlayerVsNearestMonster_unarmed_no_monsters_returns_NoTargetInRange()
    {
        var (melee, _, _) = CreateMeleeStack();
        var character = CreateMinimalHumanCharacter();

        var r = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = character,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });

        Assert.That(r.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));
        Assert.That(r.ConsumedSwingAtTarget, Is.False);
    }

    [Test]
    public void ResolveMonsterVsPlayer_dungeon_index_mismatch_returns_NoTargetInRange_without_resolving_combat()
    {
        var (melee, combat, _) = CreateMeleeStack();
        var fired = false;
        combat.CombatResolved += (_, _, _) => fired = true;

        var attacker = new MonsterInstance
        {
            DungeonIndex = 2,
            Name = "Orc",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        var player = CreateMinimalHumanCharacter();

        var result = melee.ResolveMonsterVsPlayer(new MonsterMeleeAttackRequest
        {
            Attacker = attacker,
            Player = player,
            PlayerAbsX = 5f,
            PlayerAbsY = 5f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 1
        });

        Assert.That(result.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));
        Assert.That(fired, Is.False);
    }

    [Test]
    public void ResolveMonsterVsPlayer_forward_swing_out_of_contact_returns_NoTargetInRange()
    {
        var (melee, _, _) = CreateMeleeStack();
        var attacker = new MonsterInstance
        {
            DungeonIndex = 1,
            DepthLevel = 0,
            X = 0f,
            Y = 0f,
            FacingAngle = 0f,
            Name = "Orc",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        var player = CreateMinimalHumanCharacter();
        var result = melee.ResolveMonsterVsPlayer(new MonsterMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            Player = player,
            PlayerAbsX = 6f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 1
        });

        Assert.That(result.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));
    }

    [Test]
    public void ResolvePlayerVsNearestMonster_side_swing_without_contact_returns_NoTargetInRange()
    {
        var (melee, _, monsterService) = CreateMeleeStack();
        var target = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 6f,
            Y = 0f,
            Name = "Target",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { target });

        var attacker = CreateMinimalHumanCharacter();
        attacker.X = 0f;
        attacker.Y = 0f;
        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Side,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });

        Assert.That(result.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));
    }

    private static (CreatureMeleeCombatService Melee, CombatService Combat, MonsterService MonsterService) CreateMeleeStack()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = new MeleeTestDefinitionStore();
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var deathTimers = new DeathTimerService();
        var critical = new CriticalInjuryService(deathTimers);
        var severance = new SeveranceService(equip);
        var outcomeProcessor = new CombatOutcomeProcessor(severance, equip, critical, storage);
        var materials = new MaterialAggregationService();
        var durability = new Items.Combat.DurabilityService(materials);
        var damageReportPool = new DamageReportPool();
        var hitLocation = new HitLocationService();
        var wound = new WoundService();
        var injuryEffect = new InjuryEffectService();
        var injuryDefPath = Path.Combine(AppContext.BaseDirectory, "Data", "InjuryEffects");
        IInjuryEffectDefinitionService injuryDefs = new InjuryEffectDefinitionService(injuryDefPath);
        var speciesDataPath = Path.Combine(AppContext.BaseDirectory, "Data", "species");
        var speciesDefService = new SpeciesDefinitionService(speciesStore, speciesDataPath);
        var pipeline = new DamagePipelineService(
            hitLocation, wound, injuryEffect, injuryDefs, critical, speciesDefService, damageReportPool, storage);
        var combat = new CombatService(pipeline, outcomeProcessor,
            durabilityService: durability, defs: defs, itemStorage: storage);
        var monsterService = new MonsterService(speciesStore, defs, seed: 1, storage, equip);
        var melee = new CreatureMeleeCombatService(combat, monsterService, speciesStore, new Random(12345));
        return (melee, combat, monsterService);
    }

    private static Character CreateMinimalHumanCharacter()
    {
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            width: 1.0,
            height: 1.0,
            depth: 1.0,
            _ => 50.0);
        var character = new Character
        {
            SpeciesId = InitialSpeciesData.Human.Id,
            MaxHealth = 100f,
            Health = 100f,
            Strength = 15,
            Dexterity = 12
        };
        character.SetBodyParts(new[] { torso });
        return character;
    }
}
