using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

// ═══════════════════════════════════════════════════════════════════
//  Phase 9 — Body Generation at Spawn & Bleed Integration Tests
// ═══════════════════════════════════════════════════════════════════

/// <summary>
/// Minimal IDefinitionStore for spawn tests — only TryGetMaterial is needed
/// for body-part density resolution. All other members throw or return defaults.
/// </summary>
file sealed class MinimalDefinitionStore : IDefinitionStore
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
    public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotImplementedException();
    public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
}

[TestFixture]
public class MonsterSpawnBodyTests
{
    private static SpeciesDefinitionStore MakeSeededStore()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        return store;
    }

    /// <summary>
    /// Creates several rooms so the RNG-based room allocation
    /// (Next(0, max+1)) is virtually guaranteed to allocate at least one monster.
    /// </summary>
    private static List<SphereDungeonLayout.RoomInfo> MakeRooms(int levelIndex = 0, int count = 10)
    {
        var rooms = new List<SphereDungeonLayout.RoomInfo>();
        for (int i = 0; i < count; i++)
        {
            rooms.Add(new SphereDungeonLayout.RoomInfo(
                Id: i, LevelIndex: levelIndex, CenterAbsX: 50 + i * 20, CenterAbsY: 50,
                RadiusTiles: 5, Shape: SphereDungeonLayout.RoomShape.Circle));
        }
        return rooms;
    }

    private static readonly List<SphereDungeonLayout.CorridorInfo> NoCorridors = new();

    [Test]
    public void SpawnedMonster_WithSpeciesStore_HasBodyParts()
    {
        var store = MakeSeededStore();
        var defs = new MinimalDefinitionStore();

        var service = new MonsterService(
            store, defs, seed: 42,
            maxMonstersPerRoom: 10,
            maxPerLevelOverride: 100);

        service.SpawnForLevel(MakeRooms(levelIndex: 1), NoCorridors, depthLevel: 1);
        var monsters = service.Monsters;

        Assert.That(monsters, Is.Not.Empty, "At least one monster should have spawned");

        foreach (var m in monsters)
        {
            Assert.That(m.BodyParts, Is.Not.Empty,
                $"Monster {m.Name} at ({m.X:F1},{m.Y:F1}) should have body parts from species definition");
        }
    }

    [Test]
    public void SpawnedMonster_AlwaysHasBodyParts()
    {
        var store = MakeSeededStore();
        var defs = new MinimalDefinitionStore();

        var service = new MonsterService(
            store, defs, seed: 42,
            maxMonstersPerRoom: 10,
            maxPerLevelOverride: 100);

        service.SpawnForLevel(MakeRooms(), NoCorridors, depthLevel: 0);
        var monsters = service.Monsters;

        Assert.That(monsters, Is.Not.Empty, "At least one monster should have spawned");

        foreach (var m in monsters)
        {
            Assert.That(m.BodyParts, Is.Not.Empty,
                $"Monster {m.Name} should always have body parts from species store");
        }
    }

    [Test]
    public void SpawnedMonster_BodyParts_HaveMassAndBlood()
    {
        var store = MakeSeededStore();
        var defs = new MinimalDefinitionStore();

        var service = new MonsterService(
            store, defs, seed: 42,
            maxMonstersPerRoom: 10,
            maxPerLevelOverride: 100);

        service.SpawnForLevel(MakeRooms(levelIndex: 0), NoCorridors, depthLevel: 0);
        var monster = service.Monsters.First();

        Assert.That(monster.BodyParts.All(p => p.Mass > 0),
            "All body parts should have positive mass");

        Assert.That(monster.Blood.TotalVolume, Is.GreaterThan(0.0),
            "Monster should have positive total blood volume after body generation");
        Assert.That(monster.Blood.BloodRatio, Is.EqualTo(1.0).Within(1e-10),
            "Fresh monster should be at 100% blood");
    }

    [Test]
    public void SpawnedMonster_ReadsCombatProfileStats()
    {
        var store = MakeSeededStore();
        var defs = new MinimalDefinitionStore();

        var service = new MonsterService(
            store, defs, seed: 42,
            maxMonstersPerRoom: 10,
            maxPerLevelOverride: 100);

        service.SpawnForLevel(MakeRooms(levelIndex: 0), NoCorridors, depthLevel: 0);
        var monster = service.Monsters.First();

        var combatProfile = store.GetCombatProfile(monster.SpeciesId);
        Assert.That(monster.BaseDamage, Is.EqualTo((float)combatProfile.BaseDamage),
            "Monster should use BaseDamage from SpeciesCombatProfile");
        Assert.That(monster.VisionRange, Is.EqualTo(combatProfile.VisionRange),
            "Monster should use VisionRange from SpeciesCombatProfile");
    }
}

[TestFixture]
public class MonsterBleedIntegrationTests
{
    [Test]
    public void UnwoundedMonster_BloodMultipliersAreOne()
    {
        var creature = MakeCreatureWithParts();

        Assert.That(creature.BloodSpeedMultiplier, Is.EqualTo(1.0).Within(1e-10));
        Assert.That(creature.BloodStrengthMultiplier, Is.EqualTo(1.0).Within(1e-10));
    }

    [Test]
    public void WoundedMonster_BloodMultipliersDecrease()
    {
        var creature = MakeCreatureWithParts();
        var bleed = new BleedService();

        creature.BodyParts[0].CurrentWound = WoundSeverity.DeepWound;

        for (int i = 0; i < 50; i++)
            bleed.Update(creature, 0.1);

        Assert.That(creature.Blood.BloodRatio, Is.LessThan(1.0),
            "Blood ratio should decrease after wounds bleed");
        Assert.That(creature.BloodSpeedMultiplier, Is.LessThan(1.0),
            "BloodSpeedMultiplier should decrease with blood loss");
        Assert.That(creature.BloodStrengthMultiplier, Is.LessThan(1.0),
            "BloodStrengthMultiplier should decrease with blood loss");
    }

    [Test]
    public void SevereBloodLoss_CausesDeath()
    {
        var creature = MakeCreatureWithParts();
        var bleed = new BleedService();

        foreach (var part in creature.BodyParts)
            part.CurrentWound = WoundSeverity.DeepWound;

        bool died = false;
        for (int i = 0; i < 1000; i++)
        {
            var result = bleed.Update(creature, 0.1);
            if (result.DeathOccurred)
            {
                died = true;
                break;
            }
        }

        Assert.That(died, Is.True, "Severe blood loss should eventually cause death");
        Assert.That(creature.IsDead, Is.True);
    }

    [Test]
    public void MonsterWithoutBodyParts_MultipliersAreOne()
    {
        var monster = new MonsterInstance
        {
            SpeciesId = "orc",
            Health = 100,
            MaxHealth = 100,
            State = MonsterState.Alive
        };

        Assert.That(monster.BloodSpeedMultiplier, Is.EqualTo(1.0).Within(1e-10));
        Assert.That(monster.BloodStrengthMultiplier, Is.EqualTo(1.0).Within(1e-10));
    }

    private static CreatureEntity MakeCreatureWithParts()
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
}
