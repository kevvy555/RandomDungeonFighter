using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Containers;

[TestFixture]
public sealed class ContainerWearSlotsTest
{
    [Test]
    public void TryGetWearSlots_returns_slots_from_container_part_def()
    {
        var defs = new WearableBagDefinitionStore();
        var partId = EntityId.New();
        var bag = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), partId);
        bag.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("container_test_bag"),
            new DefinitionId("mat_cloth"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.22,
            depth: 0.1);
        bag.Parts[partId].Compartment = new Compartment { SourcePartId = partId, MaxVolume = 5 };

        var ok = ContainerWearSlots.TryGetWearSlots(bag, defs, out var slots);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(slots, Does.Contain(BodyPartType.Torso));
            Assert.That(ContainerWearSlots.IsWearableContainer(bag, defs), Is.True);
        });
    }

    [Test]
    public void TryGetWearSlots_false_when_no_compartment()
    {
        var defs = new WearableBagDefinitionStore();
        var partId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), partId);
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("container_test_bag"),
            new DefinitionId("mat_cloth"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);

        Assert.That(ContainerWearSlots.TryGetWearSlots(item, defs, out _), Is.False);
    }

    private sealed class WearableBagDefinitionStore : IDefinitionStore
    {
        private readonly PartDef _bag = new(
            new DefinitionId("container_test_bag"),
            "Test Bag",
            PartCategory.Structural,
            DefaultWidth: 0.2,
            DefaultHeight: 0.22,
            DefaultDepth: 0.1,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: Array.Empty<EffectBinding>(),
            DefaultSprite: null,
            WearableOnBodyParts: new[] { BodyPartType.Torso });

        public DefinitionVersion DefinitionVersion => new("test-wear-v1");
        public HardLimitsDef Limits => DefaultHardLimits.Create();

        public MaterialDef GetMaterial(DefinitionId id) =>
            new(id, "Cloth", new MaterialProps(500, 1, 1, 1, 0, 0, 1, 0));

        public PartDef GetPart(DefinitionId id) => TryGetPart(id, out var p) ? p : throw new KeyNotFoundException();
        public bool TryGetPart(DefinitionId id, out PartDef part)
        {
            part = id.Value == "container_test_bag" ? _bag : null!;
            return id.Value == "container_test_bag";
        }

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material) { material = GetMaterial(id); return true; }
        public EffectDef GetEffect(DefinitionId id) => throw new NotSupportedException();
        public SkillDef GetSkill(DefinitionId id) => throw new NotSupportedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotSupportedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotSupportedException();
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = null!; return false; }
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = null!; return false; }
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = null!; return false; }
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = null!; return false; }
        public IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
        public IReadOnlyList<PartDef> GetAllParts() => new[] { _bag };
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotSupportedException();
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
    }
}
