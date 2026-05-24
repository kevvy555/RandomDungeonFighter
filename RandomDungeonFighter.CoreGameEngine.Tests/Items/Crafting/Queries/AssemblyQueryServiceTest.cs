using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Crafting.Queries;

[TestFixture]
public sealed class AssemblyQueryServiceTest
{
    private sealed class AssemblyTestDefinitionStore : IDefinitionStore
    {
        private readonly Dictionary<DefinitionId, PartDef> _parts = new()
        {
            [new DefinitionId("part_handle")] = new PartDef(
                new DefinitionId("part_handle"), "Handle", PartCategory.Structural,
                DefaultWidth: 0.2, DefaultHeight: 0.05, DefaultDepth: 0.05,
                Anchors:
                [
                    new AnchorDef("major_a", AnchorKind.Major, AllowsMultipleChildren: false, MaxChildren: 1)
                ],
                Effects: Array.Empty<EffectBinding>(),
                DefaultSprite: null,
                CombatDamageType: WeaponType.Blunt,
                ContactWeight: 1.0),
            [new DefinitionId("part_blade")] = new PartDef(
                new DefinitionId("part_blade"), "Blade", PartCategory.Structural,
                DefaultWidth: 0.4, DefaultHeight: 0.02, DefaultDepth: 0.05,
                Anchors:
                [
                    new AnchorDef("major_b", AnchorKind.Major, AllowsMultipleChildren: false, MaxChildren: 1)
                ],
                Effects: Array.Empty<EffectBinding>(),
                DefaultSprite: null,
                CombatDamageType: WeaponType.Slashing,
                ContactWeight: 1.0),
        };

        public DefinitionVersion DefinitionVersion { get; } = new("test-assembly-v1");
        public HardLimitsDef Limits { get; } = StubDefinitions.CreateStore().Limits;

        public MaterialDef GetMaterial(DefinitionId id) => StubDefinitions.CreateStore().GetMaterial(id);
        public PartDef GetPart(DefinitionId id) => _parts[id];
        public EffectDef GetEffect(DefinitionId id) => throw new NotSupportedException();
        public SkillDef GetSkill(DefinitionId id) => throw new NotSupportedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotSupportedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotSupportedException();
        public bool TryGetMaterial(DefinitionId id, out MaterialDef material) => StubDefinitions.CreateStore().TryGetMaterial(id, out material);
        public bool TryGetPart(DefinitionId id, out PartDef part) => _parts.TryGetValue(id, out part!);
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = null!; return false; }
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = null!; return false; }
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = null!; return false; }
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = null!; return false; }
        public IReadOnlyList<MaterialDef> GetAllMaterials() => StubDefinitions.CreateStore().GetAllMaterials();
        public IReadOnlyList<PartDef> GetAllParts() => _parts.Values.ToList();
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => [];
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotSupportedException();
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => [];
    }

    private static ValidationContext CreateValidationContext(HardLimitsDef limits) =>
        new(GameMode.PvE, new DefinitionVersion("test"), limits, ValidationScope.Assembly);

    private static ItemInstance CreateTwoPartItem()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart(root, "part_handle");
        item.Parts[child] = MakePart(child, "part_blade");
        return item;
    }

    private static ItemPartComponent MakePart(EntityId id, string definitionId) =>
        new(
            id,
            new DefinitionId(definitionId),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            transform: Transform3D.Identity,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);

    [Test]
    public void GetParentAnchorSlots_returns_major_slots_for_parent()
    {
        var defs = new AssemblyTestDefinitionStore();
        var item = CreateTwoPartItem();
        var root = item.RootPartId;
        var service = new AssemblyQueryService();

        var slots = service.GetParentAnchorSlots(item, root, AnchorKind.Major, defs);

        Assert.That(slots, Has.Count.EqualTo(1));
        Assert.That(slots[0].AnchorSlotId, Is.EqualTo("major_a"));
    }

    [Test]
    public void CanAttach_rejects_self_attachment()
    {
        var defs = new AssemblyTestDefinitionStore();
        var item = CreateTwoPartItem();
        var root = item.RootPartId;
        var service = new AssemblyQueryService();
        var ctx = CreateValidationContext(defs.Limits);

        var result = service.CanAttach(item, root, root, AnchorKind.Major, "major_a", defs, ctx);

        Assert.That(result.IsAttachable, Is.False);
        Assert.That(result.Reasons, Does.Contain("Cannot attach a part to itself."));
    }

    [Test]
    public void CanAttach_allows_valid_major_link()
    {
        var defs = new AssemblyTestDefinitionStore();
        var item = CreateTwoPartItem();
        var root = item.RootPartId;
        var child = item.Parts.Keys.First(id => !id.Equals(root));
        var service = new AssemblyQueryService();
        var ctx = CreateValidationContext(defs.Limits);

        var result = service.CanAttach(item, root, child, AnchorKind.Major, "major_a", defs, ctx);

        Assert.That(result.IsAttachable, Is.True);
    }

    [Test]
    public void GetConnectedParts_traverses_undirected_graph()
    {
        var item = CreateTwoPartItem();
        var root = item.RootPartId;
        var child = item.Parts.Keys.First(id => !id.Equals(root));
        item.Connections.Add(new ConnectionInstance(root, child, AnchorKind.Major, "major_a"));

        var service = new AssemblyQueryService();
        var connected = service.GetConnectedParts(item, root);

        Assert.That(connected, Has.Count.EqualTo(2));
        Assert.That(connected, Does.Contain(child));
    }
}
