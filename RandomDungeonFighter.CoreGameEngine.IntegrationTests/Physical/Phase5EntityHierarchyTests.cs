using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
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
//  Phase 5.10 — Entity Hierarchy Integration Tests
// ═══════════════════════════════════════════════════════════════════

/// <summary>
/// Minimal IDefinitionStore — reuses the same pattern from Phase9 tests.
/// </summary>
file sealed class Phase5DefinitionStore : IDefinitionStore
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
public class CreatureFromSpeciesTests
{
    private static Func<DefinitionId, double> Resolver => _ => 985.0;

    [Test]
    public void CreatureFromSpecies_HasCorrectBodyParts()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.GetSpecies("human");
        var generator = new SpeciesBodyGenerator();

        var parts = generator.Generate(species, seed: 123);
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(parts);

        Assert.That(creature.BodyParts, Is.Not.Empty,
            "Creature from species should have body parts");

        var partTypes = creature.BodyParts.Select(p => p.PartType).Distinct().ToList();
        Assert.That(partTypes, Does.Contain(BodyPartType.Head));
        Assert.That(partTypes, Does.Contain(BodyPartType.Torso));
        Assert.That(partTypes, Does.Contain(BodyPartType.UpperLeg));
        Assert.That(partTypes, Does.Contain(BodyPartType.UpperArm));
    }

    [Test]
    public void CreatureFromSpecies_HasPositiveMass()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.GetSpecies("orc");
        var generator = new SpeciesBodyGenerator();

        var parts = generator.Generate(species, seed: 42, densityResolver: Resolver);
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(parts);

        Assert.That(creature.Mass, Is.GreaterThan(0.0),
            "Creature mass should be positive (sum of body part masses)");

        foreach (var part in creature.BodyParts)
        {
            Assert.That(part.Mass, Is.GreaterThan(0.0),
                $"Body part {part.PartType} should have positive mass");
        }
    }

    [Test]
    public void CreatureFromSpecies_HasBloodVolume()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.GetSpecies("dwarf");
        var generator = new SpeciesBodyGenerator();

        var parts = generator.Generate(species, seed: 99, densityResolver: Resolver);
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(parts);

        Assert.That(creature.Blood.TotalVolume, Is.GreaterThan(0.0),
            "Creature blood volume should be positive after body generation");
        Assert.That(creature.Blood.BloodRatio, Is.EqualTo(1.0).Within(1e-10),
            "Fresh creature should start at 100% blood");
        Assert.That(creature.Blood.IsLethalLoss, Is.False,
            "Fresh creature should not be in lethal blood loss");
    }

    [Test]
    public void CreatureFromSpecies_Deterministic()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.GetSpecies("elf");
        var generator = new SpeciesBodyGenerator();

        var parts1 = generator.Generate(species, seed: 777, densityResolver: Resolver);
        var parts2 = generator.Generate(species, seed: 777, densityResolver: Resolver);

        Assert.That(parts1.Count, Is.EqualTo(parts2.Count),
            "Same seed should produce same number of parts");

        for (int i = 0; i < parts1.Count; i++)
        {
            Assert.That(parts1[i].PartType, Is.EqualTo(parts2[i].PartType));
            Assert.That(parts1[i].Mass, Is.EqualTo(parts2[i].Mass).Within(1e-10));
        }
    }
}

[TestFixture]
public class ICreatureStatsBloodModifierTests
{
    [Test]
    public void CreatureEntity_BloodStrengthMultiplier_ViaInterface()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        Func<DefinitionId, double> resolver = _ => 1000.0;
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, resolver) { BleedRateMultiplier = 1.5 }
        };
        creature.SetBodyParts(parts);

        ICreatureStats stats = creature;
        Assert.That(stats.BloodStrengthMultiplier, Is.EqualTo(1.0).Within(1e-10),
            "Full-blood creature should have 1.0 strength multiplier via ICreatureStats");

        // Drain some blood — use small time steps to partially drain without killing
        creature.BodyParts[0].CurrentWound = WoundSeverity.Cut;
        var bleed = new BleedService();
        var totalBlood = creature.Blood.TotalVolume;
        // Bleed until roughly half blood remains
        while (creature.Blood.CurrentVolume > totalBlood * 0.4 && !creature.IsDead)
            bleed.Update(creature, 0.01);

        Assert.That(creature.IsDead, Is.False, "Creature should still be alive at ~40% blood");
        Assert.That(stats.BloodStrengthMultiplier, Is.LessThan(1.0),
            "Blood-drained creature should have reduced strength multiplier via ICreatureStats");
        Assert.That(stats.BloodStrengthMultiplier, Is.GreaterThan(0.0),
            "Strength multiplier should remain positive while creature is alive");
    }

    [Test]
    public void MinimalCreatureStats_BloodStrengthMultiplier_IsOne()
    {
        ICreatureStats stats = new MinimalCreatureStats(EntityId.New());

        Assert.That(stats.BloodStrengthMultiplier, Is.EqualTo(1.0).Within(1e-10),
            "MinimalCreatureStats should always return 1.0 for BloodStrengthMultiplier");
    }

    [Test]
    public void CreatureWithoutBodyParts_BloodStrengthMultiplier_IsOne()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };

        ICreatureStats stats = creature;
        Assert.That(stats.BloodStrengthMultiplier, Is.EqualTo(1.0).Within(1e-10),
            "Creature without body parts should return 1.0 (direct-HP mode fallback)");
    }
}

// ═══════════════════════════════════════════════════════════════════
//  Phase 5.10 — Monster Creature Persistence Round-Trip Tests
// ═══════════════════════════════════════════════════════════════════

[TestFixture]
public class MonsterPersistenceRoundTripTests
{
    private static Func<DefinitionId, double> Resolver => _ => 985.0;

    [Test]
    public void Monster_BodyParts_And_Blood_Survive_SaveLoad_RoundTrip()
    {
        // Arrange: create a monster with body parts and apply a wound
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.GetSpecies("orc");
        var generator = new SpeciesBodyGenerator();

        var monster = new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = "orc",
            Health = 80f,
            MaxHealth = 100f,
            BaseDamage = 15f,
            SpeedTilesPerSecond = 3.5f,
            SpritePrefix = "orc",
            DeadSpritePath = "Sprites/Orc/Dead",
        };

        var parts = generator.Generate(species, seed: 42, densityResolver: Resolver);
        monster.SetBodyParts(parts);

        // Apply a wound to the first body part
        var woundedPart = monster.BodyParts[0];
        woundedPart.CurrentWound = WoundSeverity.Cut;

        // Drain some blood
        monster.Blood.CurrentVolume = monster.Blood.TotalVolume * 0.7;

        // Act: serialize via reflection (private static methods)
        var serializeMethod = typeof(global::RandomDungeonFighter.CoreGameEngine.Gameplay.SaveGameSerializer)
            .GetMethod("SerializeMonster",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var deserializeMethod = typeof(global::RandomDungeonFighter.CoreGameEngine.Gameplay.SaveGameSerializer)
            .GetMethod("DeserializeMonster",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.That(serializeMethod, Is.Not.Null, "SerializeMonster should exist");
        Assert.That(deserializeMethod, Is.Not.Null, "DeserializeMonster should exist");

        var dto = (Models.MonsterInstanceDto)serializeMethod!.Invoke(null, new object[] { monster })!;
        var restored = (MonsterInstance)deserializeMethod!.Invoke(null, new object[] { dto })!;

        // Assert: body parts preserved
        Assert.That(restored.BodyParts.Count, Is.EqualTo(monster.BodyParts.Count),
            "Body part count should be preserved");

        // Assert: wound state preserved
        var restoredWounded = restored.BodyParts[0];
        Assert.That(restoredWounded.CurrentWound, Is.EqualTo(WoundSeverity.Cut),
            "Wound severity should survive round-trip");

        // Assert: blood state preserved
        Assert.That(restored.Blood.TotalVolume, Is.EqualTo(monster.Blood.TotalVolume).Within(0.001),
            "Blood total volume should survive round-trip");
        Assert.That(restored.Blood.CurrentVolume, Is.EqualTo(monster.Blood.CurrentVolume).Within(0.001),
            "Blood current volume should survive round-trip");
        Assert.That(restored.Blood.BloodRatio, Is.EqualTo(0.7).Within(0.01),
            "Blood ratio should be ~70% after round-trip");

        // Assert: basic monster fields preserved
        Assert.That(restored.SpeciesId, Is.EqualTo("orc"));
        Assert.That(restored.BaseDamage, Is.EqualTo(15f));
    }

    [Test]
    public void Monster_Without_BodyParts_Survives_SaveLoad()
    {
        // Legacy monster without body parts
        var monster = new MonsterInstance
        {
            Id = EntityId.New(),
            SpeciesId = "orc",
            Health = 50f,
            MaxHealth = 100f,
        };

        var serializeMethod = typeof(global::RandomDungeonFighter.CoreGameEngine.Gameplay.SaveGameSerializer)
            .GetMethod("SerializeMonster",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var deserializeMethod = typeof(global::RandomDungeonFighter.CoreGameEngine.Gameplay.SaveGameSerializer)
            .GetMethod("DeserializeMonster",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        var dto = (Models.MonsterInstanceDto)serializeMethod!.Invoke(null, new object[] { monster })!;
        var restored = (MonsterInstance)deserializeMethod!.Invoke(null, new object[] { dto })!;

        Assert.That(restored.BodyParts.Count, Is.EqualTo(0),
            "Legacy monster should have no body parts");
        Assert.That(restored.Health, Is.EqualTo(50f).Within(0.1f));
        Assert.That(restored.MaxHealth, Is.EqualTo(100f).Within(0.1f));
    }
}
