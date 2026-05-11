using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures.Monsters;

[TestFixture]
public class MonsterServiceHitBurstTest
{
    [Test]
    public void AddHitBurst_creates_request_with_correct_wound_type()
    {
        var service = TestMonsterServiceFactory.Create();

        service.AddHitBurst(10f, 20f, 0, 0, 50.0, 100f, 0xFF0000FF);

        Assert.That(service.PendingHitBursts, Has.Count.EqualTo(1));
        var burst = service.PendingHitBursts[0];
        Assert.That(burst.WorldX, Is.EqualTo(10f));
        Assert.That(burst.WorldY, Is.EqualTo(20f));
        Assert.That(burst.DamageRatio, Is.EqualTo(0.5).Within(0.01));
        Assert.That(burst.WoundType, Is.EqualTo(WoundSeverity.DeepWound));
    }

    [Test]
    public void AddHitBurst_scratch_for_low_damage()
    {
        var service = TestMonsterServiceFactory.Create();

        service.AddHitBurst(5f, 5f, 0, 0, 5.0, 100f, 0xFF0000FF);

        Assert.That(service.PendingHitBursts, Has.Count.EqualTo(1));
        Assert.That(service.PendingHitBursts[0].WoundType, Is.EqualTo(WoundSeverity.Scratch));
    }

    [Test]
    public void AddHitBurst_cut_for_medium_damage()
    {
        var service = TestMonsterServiceFactory.Create();

        service.AddHitBurst(5f, 5f, 0, 0, 15.0, 100f, 0xFF0000FF);

        Assert.That(service.PendingHitBursts, Has.Count.EqualTo(1));
        Assert.That(service.PendingHitBursts[0].WoundType, Is.EqualTo(WoundSeverity.Cut));
    }

    [Test]
    public void Multiple_bursts_accumulate_within_frame()
    {
        var service = TestMonsterServiceFactory.Create();

        service.AddHitBurst(1f, 1f, 0, 0, 10.0, 100f, 0xFF0000FF);
        service.AddHitBurst(2f, 2f, 0, 0, 40.0, 100f, 0x00FF00FF);

        Assert.That(service.PendingHitBursts, Has.Count.EqualTo(2));
        Assert.That(service.PendingHitBursts[1].BloodColorPacked, Is.EqualTo(0x00FF00FF));
    }
}

/// <summary>
/// Minimal factory for creating a testable <see cref="MonsterService"/> without full DI wiring.
/// </summary>
file static class TestMonsterServiceFactory
{
    public static MonsterService Create()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = new TestMonsterServiceMinimalDefs();
        return new MonsterService(speciesStore, defs, seed: 42);
    }
}

file sealed class TestMonsterServiceMinimalDefs : IDefinitionStore
{
    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits => throw new NotImplementedException();
    public MaterialDef GetMaterial(DefinitionId id) => throw new NotImplementedException();
    public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
    public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
    public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
    public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
    {
        material = default!;
        return false;
    }
    public bool TryGetPart(DefinitionId id, out PartDef part) { part = default!; return false; }
    public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
    public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
    public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
    public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
    public System.Collections.Generic.IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
    public System.Collections.Generic.IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();
    public System.Collections.Generic.IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId)
        => Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType)
        => throw new NotImplementedException();
    public System.Collections.Generic.IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId)
        => Enumerable.Empty<ProcessType>();
}
