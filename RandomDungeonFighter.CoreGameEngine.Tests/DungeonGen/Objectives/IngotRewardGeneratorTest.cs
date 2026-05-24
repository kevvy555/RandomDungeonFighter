using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Tests.DungeonGen.Objectives;

[TestFixture]
public sealed class IngotRewardGeneratorTest
{
    [Test]
    public void Generate_noRefinedMetalMaterials_returnsEmptyList()
    {
        var defs = MakeStore(refinedMetalCount: 0);
        var result = IngotRewardGenerator.Generate(difficulty: 5, defs, new Random(42));

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void Generate_withRefinedMetals_returnsNonEmptyList()
    {
        var defs = MakeStore(refinedMetalCount: 3);
        var result = IngotRewardGenerator.Generate(difficulty: 3, defs, new Random(1));

        Assert.That(result, Is.Not.Empty);
    }

    [Test]
    public void Generate_resultCount_isBetween1And3()
    {
        var defs = MakeStore(refinedMetalCount: 5);

        for (int seed = 0; seed < 20; seed++)
        {
            var result = IngotRewardGenerator.Generate(difficulty: 4, defs, new Random(seed));
            Assert.That(result.Count, Is.GreaterThanOrEqualTo(1).And.LessThanOrEqualTo(3));
        }
    }

    [Test]
    public void Generate_singleMaterial_alwaysReturnsSingleEntry()
    {
        var defs = MakeStore(refinedMetalCount: 1);
        var result = IngotRewardGenerator.Generate(difficulty: 2, defs, new Random(99));

        Assert.That(result.Count, Is.EqualTo(1));
    }

    [Test]
    public void Generate_difficulty1_allWeightsAtLeast1kg()
    {
        var defs = MakeStore(refinedMetalCount: 3);

        for (int seed = 0; seed < 15; seed++)
        {
            var result = IngotRewardGenerator.Generate(difficulty: 1, defs, new Random(seed));
            foreach (var (_, weight) in result)
            {
                Assert.That(weight, Is.GreaterThanOrEqualTo(1.0));
            }
        }
    }

    [Test]
    public void Generate_higherDifficulty_producesHigherAverageWeight()
    {
        var defs = MakeStore(refinedMetalCount: 1);

        double avgLow = Enumerable.Range(0, 20)
            .Select(s => IngotRewardGenerator.Generate(1, defs, new Random(s)).Sum(r => r.WeightKg))
            .Average();

        double avgHigh = Enumerable.Range(0, 20)
            .Select(s => IngotRewardGenerator.Generate(10, defs, new Random(s)).Sum(r => r.WeightKg))
            .Average();

        Assert.That(avgHigh, Is.GreaterThan(avgLow));
    }

    // ิ๖วิ๖ว Helpers ิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖วิ๖ว

    private static IDefinitionStore MakeStore(int refinedMetalCount)
    {
        var materials = new List<MaterialDef>();
        for (int i = 0; i < refinedMetalCount; i++)
        {
            materials.Add(new MaterialDef(
                Id: new DefinitionId($"mat_refined_{i}"),
                DisplayName: $"Refined Metal {i}",
                BaseProps: new MaterialProps(7850, 250, 80, 0.3, 0, 0, 40, 0),
                Category: MaterialCategory.RefinedMetal));
        }

        return new MinimalDefinitionStore(materials);
    }

    private sealed class MinimalDefinitionStore : IDefinitionStore
    {
        private readonly IReadOnlyList<MaterialDef> _materials;

        public MinimalDefinitionStore(IReadOnlyList<MaterialDef> materials) =>
            _materials = materials;

        public DefinitionVersion DefinitionVersion => new("v1");
        public HardLimitsDef Limits => null!;

        public IReadOnlyList<MaterialDef> GetAllMaterials() => _materials;

        public IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();

        public MaterialDef GetMaterial(DefinitionId id) =>
            _materials.First(m => m.Id == id);

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = _materials.FirstOrDefault(m => m.Id == id)!;
            return material is not null;
        }

        public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetPart(DefinitionId id, out PartDef part) { part = null!; return false; }
        public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = null!; return false; }
        public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = null!; return false; }
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = null!; return false; }
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = null!; return false; }
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Array.Empty<ProcessingRecipeDef>();
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => null!;
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Array.Empty<ProcessType>();
    }
}
