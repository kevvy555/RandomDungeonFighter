using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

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
    private static readonly AttackMotionPhase ForwardPhase = AttackMotionScripts.Forward.Phases[0];
    private static readonly AttackMotionPhase SidePhase = AttackMotionScripts.Side.Phases[0];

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
    public void ResolvePlayerVsNearestMonster_broken_weapon_returns_WeaponBroken_without_consuming_swing()
    {
        var (melee, _, monsterService, storage) = CreateMeleeStack();
        var target = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 0f,
            Y = -1.2f,
            Name = "Target",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { target });

        var attacker = CreateMinimalHumanCharacter();
        attacker.FacingAngle = 0f;
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 1.4, partWidthMetres: 0.4);
        var weaponId = attacker.MainHandItemId!.Value;
        var weapon = storage.GetItem(weaponId);
        weapon!.LifecycleState = ItemLifecycleState.Broken;

        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
        });

        Assert.That(result.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.WeaponBroken));
        Assert.That(result.ConsumedSwingAtTarget, Is.False);
    }

    [Test]
    public void WeaponMeleeUsability_IsWeaponUsableForMelee_false_when_null()
    {
        Assert.That(WeaponMeleeUsability.IsWeaponUsableForMelee(null), Is.False);
    }

    [Test]
    public void WeaponMeleeUsability_IsWeaponUsableForMelee_false_when_lifecycle_broken()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root)
        {
            LifecycleState = ItemLifecycleState.Broken
        };
        item.Parts[root] = new ItemPartComponent(
            root, new DefinitionId("p"), new DefinitionId("mat_flesh"),
            mq: 1, aq: 1, transform: new Transform3D(0, 0, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1, height: 0.1, depth: 0.1,
            densityResolver: _ => 1000.0);

        Assert.That(WeaponMeleeUsability.IsWeaponUsableForMelee(item), Is.False);
    }

    [Test]
    public void WeaponMeleeUsability_IsWeaponUsableForMelee_false_when_root_durability_zero()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root, new DefinitionId("p"), new DefinitionId("mat_flesh"),
            mq: 1, aq: 1, transform: new Transform3D(0, 0, 0, 0, 1, 1, 1),
            durability: new DurabilityState(0.0),
            instability: new InstabilityState(0),
            width: 0.1, height: 0.1, depth: 0.1,
            densityResolver: _ => 1000.0);

        Assert.That(WeaponMeleeUsability.IsWeaponUsableForMelee(item), Is.False);
    }

    [Test]
    public void WeaponMeleeUsability_IsWeaponUsableForMelee_true_when_root_has_durability()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root, new DefinitionId("p"), new DefinitionId("mat_flesh"),
            mq: 1, aq: 1, transform: new Transform3D(0, 0, 0, 0, 1, 1, 1),
            durability: new DurabilityState(0.5),
            instability: new InstabilityState(0),
            width: 0.1, height: 0.1, depth: 0.1,
            densityResolver: _ => 1000.0);

        Assert.That(WeaponMeleeUsability.IsWeaponUsableForMelee(item), Is.True);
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
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 0.8);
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
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 0.6);
        var player = CreateMinimalHumanCharacter();
        var result = melee.ResolveMonsterVsPlayer(new MonsterMeleeAttackRequest
        {
            Attacker = attacker,
            Player = player,
            PlayerAbsX = 6f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 1,
            WeaponReachTiles = 0f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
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
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 0.7);

        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = SidePhase.Shape,
            ShapeGeometry = SidePhase.Geometry,
            HeightAim = SidePhase.HeightAim,
            Posture = PostureModifier.Neutral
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
            X = -0.1f,
            Y = -1.2f,
            Name = "M1",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        var m2 = new MonsterInstance
        {
            State = MonsterState.Alive,
            DungeonIndex = 0,
            DepthLevel = 0,
            X = 0.25f,
            Y = -1.7f,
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
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 1.4, partWidthMetres: 0.4, weaponDensityKgPerM3: 180.0);

        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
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
            X = 0f,
            Y = -1.2f,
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
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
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
        EquipSimpleWeapon(attacker, storage, partHeightMetres: 0.8);

        melee.RefreshPlayerMeleeHitboxDebugPreview(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
        });
        var snap0 = melee.LastMeleeHitboxDebugSnapshot;
        Assert.That(snap0, Is.Not.Null);
        Assert.That(snap0!.WeaponPartHitboxes.Count, Is.GreaterThan(0));
        var cx0 = snap0.WeaponPartHitboxes[0].CenterX;

        melee.RefreshPlayerMeleeHitboxDebugPreview(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 3f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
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
            X = 0f,
            Y = -1.6f,
            Name = "Target",
            SpeciesId = InitialSpeciesData.Human.Id
        };
        monsterService.LoadMonsters(new[] { target });

        var attacker = CreateMinimalHumanCharacter();
        attacker.FacingAngle = 0f;

        EquipSimpleWeapon(attacker, storage, partHeightMetres: 0.2);
        var shortResult = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
        });
        Assert.That(shortResult.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));

        EquipSimpleWeapon(attacker, storage, partHeightMetres: 1.8);
        var longResult = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = 0f,
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            PlayerAbsZ = 0,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
            WeaponReachTiles = 5f,
            SwingShape = ForwardPhase.Shape,
            ShapeGeometry = ForwardPhase.Geometry,
            HeightAim = ForwardPhase.HeightAim,
            Posture = PostureModifier.Neutral
        });

        Assert.That(longResult.TargetOutcomes.Count, Is.EqualTo(1));
    }

    [Test]
    public void WeaponMeleeHitboxBuilder_weapon_origin_offsets_centers()
    {
        var partId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, partId) { Name = "TestWeapon" };
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("part_0"),
            new DefinitionId("mat_flesh"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.2, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.03,
            height: 0.4,
            depth: 0.1,
            densityResolver: _ => 1000.0);

        var facing = 0f;
        var reach = 5f;
        var a = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(item, 0f, 0f, facing, reach, ForwardPhase.Shape, ForwardPhase.Geometry);
        var b = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(item, 2f, 1f, facing, reach, ForwardPhase.Shape, ForwardPhase.Geometry);

        Assert.That(a.Count, Is.EqualTo(1));
        Assert.That(b[0].CenterX - a[0].CenterX, Is.EqualTo(2f).Within(1e-3f));
        Assert.That(b[0].CenterY - a[0].CenterY, Is.EqualTo(1f).Within(1e-3f));
    }

    [Test]
    public void WeaponMeleeHitboxBuilder_forward_at_facing_zero_extends_along_negative_world_Y()
    {
        var partId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, partId) { Name = "TestWeapon" };
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("part_0"),
            new DefinitionId("mat_flesh"),
            mq: 100,
            aq: 100,
            transform: new Transform3D(0, 0.2, 0, 0, 1, 1, 1),
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.03,
            height: 0.4,
            depth: 0.1,
            densityResolver: _ => 1000.0);

        var boxes = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(item, 0f, 0f, 0f, 5f, ForwardPhase.Shape, ForwardPhase.Geometry);
        Assert.That(boxes.Count, Is.EqualTo(1));
        var h = boxes[0];
        Assert.That(h.CenterX, Is.EqualTo(0f).Within(1e-3f));
        Assert.That(h.CenterY, Is.LessThan(0f));
        Assert.That(h.RotationRadians, Is.EqualTo(-MathF.PI * 0.5f).Within(1e-3f));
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
        var weaponImpact = ItemSystemFacadeFactory.CreateWeaponImpactPipeline(defs);
        var combat = new CombatService(pipeline, outcomeProcessor,
            weaponImpactPipeline: weaponImpact, defs: defs, itemStorage: storage);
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

    private static void EquipSimpleWeapon(
        CreatureEntity creature,
        ItemStorageService storage,
        double partHeightMetres,
        double partWidthMetres = 0.03,
        double weaponDensityKgPerM3 = 1000.0)
    {
        var partId = EntityId.New();
        EquipWeaponWithParts(creature, storage, new[] { (partId, partWidthMetres, partHeightMetres, 0.0, partHeightMetres * 0.5) }, weaponDensityKgPerM3);
    }

    private static void EquipWeaponWithParts(
        CreatureEntity creature,
        ItemStorageService storage,
        IReadOnlyList<(EntityId PartId, double WidthMetres, double HeightMetres, double XOffsetMetres, double YOffsetMetres)> parts,
        double weaponDensityKgPerM3 = 1000.0)
    {
        var itemId = EntityId.New();
        var root = parts[0].PartId;
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, root)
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
                transform: new Transform3D(p.XOffsetMetres, p.YOffsetMetres, 0, 0, 1, 1, 1),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0),
                width: p.WidthMetres,
                height: p.HeightMetres,
                depth: 0.12,
                densityResolver: _ => weaponDensityKgPerM3);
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
