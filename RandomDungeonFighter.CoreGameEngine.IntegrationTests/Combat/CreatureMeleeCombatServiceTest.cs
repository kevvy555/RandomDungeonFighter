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
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

file sealed class MeleeTestDefinitionStore : IDefinitionStore
{
    private const double FleshDensity = 985.0;

    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits { get; } = DefaultHardLimits.Create();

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
        var (melee, _, _, _) = CreateMeleeStack();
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
        var (melee, combat, _, storage) = CreateMeleeStack();
        var fired = false;
        combat.CombatResolved += (_, _, _) => fired = true;

        var attacker = new MonsterInstance
        {
            DungeonIndex = 2,
            Name = "Orc",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        EquipSimpleWeapon(attacker, storage, partHeightPx: 80);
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
        var (melee, _, _, storage) = CreateMeleeStack();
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
        EquipSimpleWeapon(attacker, storage, partHeightPx: 60);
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
        var (melee, _, monsterService, storage) = CreateMeleeStack();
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
        attacker.FacingAngle = 0f;
        EquipSimpleWeapon(attacker, storage, partHeightPx: 70);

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

    [Test]
    public void ResolvePlayerVsNearestMonster_multi_contact_resolves_all_contacted_monsters()
    {
        var (melee, _, monsterService, storage) = CreateMeleeStack();
        var m1 = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 1.2f,
            Y = -0.1f,
            Name = "M1",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        var m2 = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 1.7f,
            Y = 0.25f,
            Name = "M2",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { m1, m2 });

        var attacker = CreateMinimalHumanCharacter();
        attacker.X = 0f;
        attacker.Y = 0f;
        attacker.FacingAngle = 0f;
        attacker.Strength = 40;
        attacker.Dexterity = 35;
        EquipSimpleWeapon(attacker, storage, partHeightPx: 140, partWidthPx: 40);

        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });

        Assert.That(result.TargetOutcomes.Count, Is.EqualTo(2));
        Assert.That(result.TargetOutcomes.Select(o => o.Monster.Id).Distinct().Count(), Is.EqualTo(2));
        Assert.That(result.ConsumedSwingAtTarget, Is.True);
    }

    [Test]
    public void ResolvePlayerVsNearestMonster_multi_overlap_uses_deterministic_contacted_part()
    {
        var (melee, _, monsterService, storage) = CreateMeleeStack();
        var target = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 1.2f,
            Y = 0f,
            Name = "Target",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { target });

        var attacker = CreateMinimalHumanCharacter();
        attacker.FacingAngle = 0f;

        var partA = new EntityId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var partB = new EntityId(Guid.Parse("00000000-0000-0000-0000-000000000002"));
        EquipWeaponWithParts(attacker, storage, new[]
        {
            (partA, 35.0, 60.0, 0.0, 60.0),
            (partB, 35.0, 60.0, 0.0, 60.0)
        });

        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });

        Assert.That(result.TargetOutcomes.Count, Is.EqualTo(1));
        Assert.That(result.TargetOutcomes[0].ContactedWeaponPartId, Is.EqualTo(partA));
    }

    [Test]
    public void RefreshPlayerMeleeHitboxDebugPreview_moves_hitboxes_when_attacker_position_changes()
    {
        var (melee, _, monsterService, storage) = CreateMeleeStack();
        monsterService.LoadMonsters(Array.Empty<MonsterInstance>());
        var attacker = CreateMinimalHumanCharacter();
        EquipSimpleWeapon(attacker, storage, partHeightPx: 80);

        melee.RefreshPlayerMeleeHitboxDebugPreview(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });
        var snap0 = melee.LastMeleeHitboxDebugSnapshot;
        Assert.That(snap0, Is.Not.Null);
        Assert.That(snap0!.WeaponPartHitboxes.Count, Is.GreaterThan(0));
        var cx0 = snap0.WeaponPartHitboxes[0].CenterX;

        melee.RefreshPlayerMeleeHitboxDebugPreview(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 3f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });
        var cx1 = melee.LastMeleeHitboxDebugSnapshot!.WeaponPartHitboxes[0].CenterX;
        Assert.That(cx1, Is.EqualTo(cx0 + 3f).Within(0.001f));

        melee.ClearMeleeHitboxDebugSnapshot();
        Assert.That(melee.LastMeleeHitboxDebugSnapshot, Is.Null);
    }

    [Test]
    public void ResolvePlayerVsNearestMonster_weapon_size_changes_contact_reach()
    {
        var (melee, _, monsterService, storage) = CreateMeleeStack();
        var target = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 1.6f,
            Y = 0f,
            Name = "Target",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { target });

        var attacker = CreateMinimalHumanCharacter();
        attacker.FacingAngle = 0f;

        EquipSimpleWeapon(attacker, storage, partHeightPx: 20);
        var shortResult = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });
        Assert.That(shortResult.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));

        EquipSimpleWeapon(attacker, storage, partHeightPx: 180);
        var longResult = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            SwingType = MeleeSwingType.Forward,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0
        });

        Assert.That(longResult.TargetOutcomes.Count, Is.EqualTo(1));
    }

    private static (CreatureMeleeCombatService Melee, CombatService Combat, MonsterService MonsterService, ItemStorageService Storage) CreateMeleeStack()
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
        var attackBuilder = new CombatAttackBuilder(new CombatContactPartSelector(), new DerivedStatsService(materials));
        var pipeline = new DamagePipelineService(
            hitLocation, wound, injuryEffect, injuryDefs, critical, speciesDefService, damageReportPool, storage);
        var combat = new CombatService(pipeline, outcomeProcessor,
            durabilityService: durability, defs: defs, itemStorage: storage);
        var monsterService = new MonsterService(
            speciesStore,
            defs,
            seed: 1,
            storage,
            equip,
            attackBuilder: attackBuilder,
            injuryEffectService: injuryEffect,
            injuryDefService: injuryDefs);
        var melee = new CreatureMeleeCombatService(combat, monsterService, speciesStore, new Random(12345));
        return (melee, combat, monsterService, storage);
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

    private static void EquipSimpleWeapon(CreatureEntity creature, ItemStorageService storage, double partHeightPx, double partWidthPx = 30.0)
    {
        var partId = EntityId.New();
        EquipWeaponWithParts(creature, storage, new[] { (partId, partWidthPx, partHeightPx, 0.0, partHeightPx * 0.5) });
    }

    private static void EquipWeaponWithParts(
        CreatureEntity creature,
        ItemStorageService storage,
        IReadOnlyList<(EntityId PartId, double WidthPx, double HeightPx, double XOffsetPx, double YOffsetPx)> parts)
    {
        var itemId = EntityId.New();
        var root = parts[0].PartId;
        var item = new Items.Instances.ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, root)
        {
            Name = "TestWeapon"
        };

        for (var i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            item.Parts[p.PartId] = new ItemPartComponent(
                p.PartId,
                new DefinitionId($"part_{i}"),
                new DefinitionId("mat_flesh"),
                mq: 100,
                aq: 100,
                transform: new Transform3D(p.XOffsetPx, p.YOffsetPx, 0, 0, 1, 1, 1),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0),
                width: p.WidthPx,
                height: p.HeightPx,
                depth: 12.0,
                densityResolver: _ => 1000.0);
        }

        storage.StoreItem(item);
        creature.AddOwnedItem(item.ItemId);
        if (creature.MainHandItemId.HasValue)
            creature.TryReleaseItem(creature.MainHandItemId.Value);
        if (!creature.TryHoldItem(item.ItemId))
        {
            var bodyParts = creature.BodyParts.ToList();
            bodyParts.Add(new BodyPartComponent(
                EntityId.New(),
                new DefinitionId("mat_flesh"),
                BodyPartType.Hand,
                width: 0.4,
                height: 0.7,
                depth: 0.4,
                _ => 50.0));
            creature.SetBodyParts(bodyParts);
            if (!creature.TryHoldItem(item.ItemId))
                throw new InvalidOperationException("Failed to equip test weapon to creature hand.");
        }
    }
}
