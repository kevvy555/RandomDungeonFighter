using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.ResusableControls;

[TestFixture]
public sealed class InventoryPopupPanelTest
{
    [Test]
    public void Inspect_close_button_min_size_matches_contract()
    {
        Assert.That(InventoryInspectLayout.CloseButtonMinWidth, Is.EqualTo(100f));
        Assert.That(InventoryInspectLayout.CloseButtonMinHeight, Is.EqualTo(150f));
    }

    [TestCase(ItemCategory.Material, false)]
    [TestCase(ItemCategory.BodyPart, false)]
    [TestCase(ItemCategory.Item, false)]
    [TestCase(ItemCategory.Worn, false)]
    [TestCase(ItemCategory.Item, true)]
    [TestCase(ItemCategory.Worn, true)]
    public void Inspect_button_enabled_only_for_item_or_worn_with_selection(
        ItemCategory category,
        bool hasItemId)
    {
        var id = hasItemId ? EntityId.New() : (EntityId?)null;
        var expected = (category == ItemCategory.Item || category == ItemCategory.Worn) && hasItemId;
        Assert.That(InventoryPopupPanel.IsInspectButtonEnabled(category, id), Is.EqualTo(expected));
    }

    [Test]
    public void BuildSections_empty_parts_returns_single_placeholder_section()
    {
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), EntityId.New());
        var sections = InventoryPartInspectFormatter.BuildSections(item, null);
        Assert.That(sections, Has.Count.EqualTo(1));
        Assert.That(sections[0].Heading, Is.EqualTo("Item"));
        Assert.That(sections[0].Lines[0].Label, Is.EqualTo("Parts"));
        Assert.That(sections[0].Lines[0].Value, Is.EqualTo("None"));
    }

    [Test]
    public void BuildSections_with_stub_definitions_lists_expected_attribute_labels()
    {
        var stub = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
        var partDef = stub.GetAllParts().FirstOrDefault();
        Assert.That(partDef, Is.Not.Null, "Stub part library should contain at least one part.");

        var mat = stub.GetAllMaterials().FirstOrDefault(m => m.Id.Value == "mat_iron")
            ?? stub.GetAllMaterials().First();

        var itemId = EntityId.New();
        var partId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, partId);
        var part = new ItemPartComponent(
            partId,
            partDef!.Id,
            mat.Id,
            mq: 55,
            aq: 66,
            Transform3D.Identity,
            new DurabilityState(0.82),
            new InstabilityState(3),
            width: 0.1,
            height: 0.2,
            depth: 0.05,
            densityResolver: _ => 7850.0);
        item.Parts[partId] = part;

        var sections = InventoryPartInspectFormatter.BuildSections(item, stub);
        Assert.That(sections, Has.Count.EqualTo(1));
        var lines = sections[0].Lines.Select(l => l.Label).ToList();
        CollectionAssert.AreEqual(
            new[]
            {
                "Material", "AQ", "MQ", "Durability", "Mass", "Dimensions (m)", "Part category", "Effects",
                "Instability"
            },
            lines);

        Assert.That(sections[0].Lines.First(l => l.Label == "AQ").Value, Is.EqualTo("66"));
        Assert.That(sections[0].Lines.First(l => l.Label == "MQ").Value, Is.EqualTo("55"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Effects").Value, Is.EqualTo("None"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Instability").Value, Is.EqualTo("3"));
    }
    [Test]
    public void BuildSections_resolves_effect_display_names_when_store_provides_them()
    {
        var inner = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
        var partIdDef = new DefinitionId("inspect_test_part");
        var effectId = new DefinitionId("inspect_test_effect");
        var effect = new EffectDef(
            effectId,
            "Shock On Hit",
            EffectCategory.DamageModifier,
            TriggerType.OnImpact,
            StackingRule.DoesNotStack,
            MaxStacks: 1,
            new EffectMagnitude(Flat: 1, Multiplier: 1, ArmorPenetration: 0, Elemental: null),
            Array.Empty<ScalingInput>(),
            ResourceCost: null,
            InstabilityImpact: null);

        var partDef = new PartDef(
            partIdDef,
            "Inspect Blade",
            PartCategory.Finishing,
            DefaultWidth: 0.2,
            DefaultHeight: 0.05,
            DefaultDepth: 0.02,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: new[] { new EffectBinding(effectId) },
            DefaultSprite: null);

        var mat = inner.GetAllMaterials().First();
        var store = new EffectAugmentedDefinitionStore(inner, partDef, effect);

        var itemId = EntityId.New();
        var compId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, compId);
        item.Parts[compId] = new ItemPartComponent(
            compId,
            partIdDef,
            mat.Id,
            mq: 10,
            aq: 20,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.05,
            depth: 0.02,
            densityResolver: _ => 1000.0);

        var sections = InventoryPartInspectFormatter.BuildSections(item, store);
        Assert.That(sections[0].Lines.First(l => l.Label == "Effects").Value, Is.EqualTo("Shock On Hit"));
    }

    [Test]
    public void BuildSections_without_store_uses_na_for_material_and_effects()
    {
        var itemId = EntityId.New();
        var compId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, compId);
        item.Parts[compId] = new ItemPartComponent(
            compId,
            new DefinitionId("unknown_part"),
            new DefinitionId("unknown_mat"),
            mq: 1,
            aq: 2,
            Transform3D.Identity,
            new DurabilityState(0.5),
            new InstabilityState(7),
            width: 1,
            height: 1,
            depth: 1,
            densityResolver: null);

        var sections = InventoryPartInspectFormatter.BuildSections(item, null);
        Assert.That(sections[0].Heading, Is.EqualTo("unknown_part"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Material").Value, Is.EqualTo("N/A"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Part category").Value, Is.EqualTo("N/A"));
        Assert.That(sections[0].Lines.First(l => l.Label == "Effects").Value, Is.EqualTo("N/A"));
    }
    private sealed class EffectAugmentedDefinitionStore : IDefinitionStore
    {
        private readonly StubDefinitionStore _inner;
        private readonly PartDef _extraPart;
        private readonly EffectDef _extraEffect;

        public EffectAugmentedDefinitionStore(StubDefinitionStore inner, PartDef extraPart, EffectDef extraEffect)
        {
            _inner = inner;
            _extraPart = extraPart;
            _extraEffect = extraEffect;
        }

        public DefinitionVersion DefinitionVersion => _inner.DefinitionVersion;
        public HardLimitsDef Limits => _inner.Limits;

        public MaterialDef GetMaterial(DefinitionId id) => _inner.GetMaterial(id);
        public PartDef GetPart(DefinitionId id) =>
            TryGetPart(id, out var p) ? p : _inner.GetPart(id);

        public EffectDef GetEffect(DefinitionId id) =>
            TryGetEffect(id, out var e) ? e : _inner.GetEffect(id);

        public SkillDef GetSkill(DefinitionId id) => _inner.GetSkill(id);
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => _inner.GetProcessingRecipe(id);
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => _inner.GetProcessingStation(id);

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material) => _inner.TryGetMaterial(id, out material);

        public bool TryGetPart(DefinitionId id, out PartDef part)
        {
            if (id == _extraPart.Id)
            {
                part = _extraPart;
                return true;
            }

            return _inner.TryGetPart(id, out part);
        }

        public bool TryGetEffect(DefinitionId id, out EffectDef effect)
        {
            if (id == _extraEffect.Id)
            {
                effect = _extraEffect;
                return true;
            }

            return _inner.TryGetEffect(id, out effect);
        }

        public bool TryGetSkill(DefinitionId id, out SkillDef skill) => _inner.TryGetSkill(id, out skill);

        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) =>
            _inner.TryGetProcessingRecipe(id, out recipe);

        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) =>
            _inner.TryGetProcessingStation(id, out station);

        public IReadOnlyList<MaterialDef> GetAllMaterials() => _inner.GetAllMaterials();
        public IReadOnlyList<PartDef> GetAllParts() => _inner.GetAllParts();

        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) =>
            _inner.GetRecipesForMaterial(materialId);

        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) =>
            _inner.GetRecipeForMaterialAndProcess(materialId, processType);

        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) =>
            _inner.GetAvailableProcessTypesForMaterial(materialId);
    }
}