using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Derived;

[TestFixture]
public sealed class DungeonKeyMassTest
{
    [Test]
    public void KeyWithSmallDimensions_HasMassNearPointOneKg()
    {
        var defs = new KeyMassDefinitionStore();
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId)
        {
            LifecycleState = ItemLifecycleState.Finalized
        };
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("key"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 0.15f, 0.15f)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.02,
            height: 0.03,
            depth: 0.005);

        var stats = new DerivedStatsService(new MaterialAggregationService()).ComputeItem(item, wielder: null, defs);
        Assert.That(stats.TotalMass, Is.InRange(0.005, 0.15));
    }

    private sealed class KeyMassDefinitionStore : IDefinitionStore
    {
        public DefinitionVersion DefinitionVersion => new("v1.0-test");
        public HardLimitsDef Limits => DefaultHardLimits.Create();

        public MaterialDef GetMaterial(DefinitionId id) =>
            TryGetMaterial(id, out var mat) ? mat : throw new KeyNotFoundException(id.Value);

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = new MaterialDef(
                id,
                "Iron",
                new MaterialProps(7800, 1, 1, 1, 0, 0, 1, 0),
                CategoryGroup: MaterialCategoryGroup.HeavyLayer);
            return true;
        }

        public bool TryGetPart(DefinitionId id, out PartDef part)
        {
            part = new PartDef(id, "Key", PartCategory.Finishing, 0.02, 0.03, 0.005, [], [], DefaultSprite: null);
            return true;
        }

        public PartDef GetPart(DefinitionId id) => TryGetPart(id, out var p) ? p : throw new KeyNotFoundException(id.Value);
        public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
        public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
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
}
