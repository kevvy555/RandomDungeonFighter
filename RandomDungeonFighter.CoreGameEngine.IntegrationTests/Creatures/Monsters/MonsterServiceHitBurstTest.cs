using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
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

file sealed class TestMonsterServiceMinimalDefs : Items.Definitions.IDefinitionStore
{
    public Items.Common.DefinitionVersion DefinitionVersion => new("v1.0-test");
    public Items.Definitions.HardLimitsDef Limits => throw new NotImplementedException();
    public Items.Definitions.MaterialDef GetMaterial(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.PartDef GetPart(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.EffectDef GetEffect(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.SkillDef GetSkill(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Processing.Definitions.ProcessingRecipeDef GetProcessingRecipe(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Processing.Definitions.ProcessingStationDef GetProcessingStation(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public bool TryGetMaterial(Items.Common.DefinitionId id, out Items.Definitions.MaterialDef material)
    {
        material = default!;
        return false;
    }
    public bool TryGetPart(Items.Common.DefinitionId id, out Items.Definitions.PartDef part) { part = default!; return false; }
    public bool TryGetEffect(Items.Common.DefinitionId id, out Items.Definitions.EffectDef effect) { effect = default!; return false; }
    public bool TryGetSkill(Items.Common.DefinitionId id, out Items.Definitions.SkillDef skill) { skill = default!; return false; }
    public bool TryGetProcessingRecipe(Items.Common.DefinitionId id, out Items.Processing.Definitions.ProcessingRecipeDef recipe) { recipe = default!; return false; }
    public bool TryGetProcessingStation(Items.Common.DefinitionId id, out Items.Processing.Definitions.ProcessingStationDef station) { station = default!; return false; }
    public System.Collections.Generic.IReadOnlyList<Items.Definitions.MaterialDef> GetAllMaterials() => Array.Empty<Items.Definitions.MaterialDef>();
    public System.Collections.Generic.IReadOnlyList<Items.Definitions.PartDef> GetAllParts() => Array.Empty<Items.Definitions.PartDef>();
    public System.Collections.Generic.IEnumerable<Items.Processing.Definitions.ProcessingRecipeDef> GetRecipesForMaterial(Items.Common.DefinitionId materialId)
        => Enumerable.Empty<Items.Processing.Definitions.ProcessingRecipeDef>();
    public Items.Processing.Definitions.ProcessingRecipeDef GetRecipeForMaterialAndProcess(Items.Common.DefinitionId materialId, Items.Processing.Enums.ProcessType processType)
        => throw new NotImplementedException();
    public System.Collections.Generic.IEnumerable<Items.Processing.Enums.ProcessType> GetAvailableProcessTypesForMaterial(Items.Common.DefinitionId materialId)
        => Enumerable.Empty<Items.Processing.Enums.ProcessType>();
}
