using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Assembly;

[TestFixture]
public sealed class WeaponItemAssemblerTest
{
    private static readonly DefinitionId StructHandle = new("struct_handle");
    private static readonly DefinitionId StructPoleLong = new("struct_pole_long");
    private static readonly DefinitionId FinishBladeShort = new("finish_blade_short");
    private static readonly DefinitionId FinishAxeHead = new("finish_axe_head");
    private static readonly DefinitionId FinishSpearPoint = new("finish_spear_point");

    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-weapon-asm-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void TryBuildSingleHead_ProducesFinalizedTwoPartWeaponWithMajorConnection()
    {
        var defs = CreateStubDefinitions();
        var owner = EntityId.New();
        var mat = new DefinitionId("mat_iron");

        var ok = WeaponItemAssembler.TryBuildSingleHead(
            defs,
            owner,
            StructHandle,
            FinishBladeShort,
            mat,
            mq: 60,
            aq: 50,
            out var item);

        Assert.That(ok, Is.True);
        Assert.That(item, Is.Not.Null);
        Assert.That(item!.LifecycleState, Is.EqualTo(ItemLifecycleState.Finalized));
        Assert.That(item.OwnerCharacterId, Is.EqualTo(owner));
        Assert.That(item.Parts.Count, Is.EqualTo(2));
        Assert.That(item.Connections.Count, Is.EqualTo(1));
        var c = item.Connections[0];
        Assert.That(c.AnchorKind, Is.EqualTo(AnchorKind.Major));
        Assert.That(c.AnchorSlotId, Is.Not.Null.And.Not.Empty);
        Assert.That(c.ParentPartId, Is.EqualTo(item.RootPartId));
    }

    [Test]
    public void TryBuildDualHead_ProducesThreePartsAndTwoConnections()
    {
        var defs = CreateStubDefinitions();
        var owner = EntityId.New();
        var mat = new DefinitionId("mat_iron");

        var ok = WeaponItemAssembler.TryBuildDualHead(
            defs,
            owner,
            StructPoleLong,
            FinishAxeHead,
            FinishSpearPoint,
            mat,
            mq: 55,
            aq: 50,
            out var item);

        Assert.That(ok, Is.True);
        Assert.That(item, Is.Not.Null);
        Assert.That(item!.Parts.Count, Is.EqualTo(3));
        Assert.That(item.Connections.Count, Is.EqualTo(2));
        Assert.That(item.Name, Does.Contain("&"));
    }

    [Test]
    public void TryBuildSingleHead_ReturnsFalseWhenStructuralPartHasNoMajorAnchors()
    {
        var defs = CreateStubDefinitions();
        var owner = EntityId.New();

        var ok = WeaponItemAssembler.TryBuildSingleHead(
            defs,
            owner,
            new DefinitionId("armour_chestplate"),
            FinishBladeShort,
            new DefinitionId("mat_iron"),
            mq: 60,
            aq: 50,
            out var item);

        Assert.That(ok, Is.False);
        Assert.That(item, Is.Null);
    }

    [Test]
    public void WeaponMaterialCandidates_FromDefinitionStore_IncludesRefinedMetalsOnly()
    {
        var defs = CreateStubDefinitions();
        var ids = WeaponMaterialCandidates.FromDefinitionStore(defs);

        Assert.That(ids, Is.Not.Empty);
        Assert.That(ids.Any(i => i.Value == "mat_iron"), Is.True);
        Assert.That(ids.Any(i => i.Value == "mat_flesh"), Is.False);
    }

    [Test]
    public void WeaponMaterialCandidates_FromDefinitionStore_RequiresStructuralSwatch()
    {
        var defs = new CandidateOnlyDefinitionStore(System.Array.Empty<PartDef>());
        var ids = WeaponMaterialCandidates.FromDefinitionStore(defs);
        Assert.That(ids.Any(i => i.Value == "mat_iron"), Is.True);
        Assert.That(ids.Any(i => i.Value == "mat_nosprite"), Is.False);
    }

    [Test]
    public void WeaponPartCandidates_FromDefinitionStore_UsesAssemblyRoles()
    {
        var defs = CreateStubDefinitions();
        var candidates = WeaponPartCandidates.FromDefinitionStore(defs);

        Assert.That(candidates.StructuralWeaponFrames, Is.Not.Empty);
        Assert.That(candidates.FinishingWeaponStriking, Is.Not.Empty);
        Assert.That(candidates.StructuralWeaponFrames.Any(i => i.Value == "struct_handle"), Is.True);
        Assert.That(candidates.StructuralWeaponFrames.Any(i => i.Value == "armour_helmet"), Is.False);
        Assert.That(candidates.FinishingWeaponStriking.Any(i => i.Value == "finish_blade_short"), Is.True);
    }

    [Test]
    public void WeaponPartCandidates_FromDefinitionStore_ExcludesLegacyUnspecifiedRoles()
    {
        var legacyStruct = new PartDef(
            Id: new DefinitionId("struct_handle"),
            DisplayName: "Handle",
            Category: PartCategory.Structural,
            DefaultWidth: 0.03,
            DefaultHeight: 0.25,
            DefaultDepth: 0.03,
            Anchors: new[] { new AnchorDef("major_0", AnchorKind.Major, false, 1) },
            Effects: System.Array.Empty<EffectBinding>(),
            DefaultSprite: null,
            AllowedMaterialCategories: null,
            StructuralAssemblyRole: StructuralAssemblyRole.Unspecified);

        var legacyFinish = new PartDef(
            Id: new DefinitionId("finish_blade_short"),
            DisplayName: "Short Blade",
            Category: PartCategory.Finishing,
            DefaultWidth: 0.03,
            DefaultHeight: 0.25,
            DefaultDepth: 0.03,
            Anchors: new[] { new AnchorDef("major_0", AnchorKind.Major, false, 1) },
            Effects: System.Array.Empty<EffectBinding>(),
            DefaultSprite: null,
            AllowedMaterialCategories: null,
            FinishingAssemblyRole: FinishingAssemblyRole.Unspecified);

        var defs = new CandidateOnlyDefinitionStore(new[] { legacyStruct, legacyFinish });
        var candidates = WeaponPartCandidates.FromDefinitionStore(defs);

        Assert.That(candidates.StructuralWeaponFrames.Any(i => i.Value == "struct_handle"), Is.False);
        Assert.That(candidates.FinishingWeaponStriking.Any(i => i.Value == "finish_blade_short"), Is.False);
    }

    [Test]
    public void DefaultWeaponCatalog_BuildShortSword_MatchesAssemblerTopology()
    {
        var defs = CreateStubDefinitions();
        var owner = EntityId.New();
        var mat = new DefinitionId("mat_iron");

        var catalogItem = DefaultWeaponCatalog.BuildShortSword(defs, owner, mat);
        var asmOk = WeaponItemAssembler.TryBuildSingleHead(
            defs,
            owner,
            StructHandle,
            FinishBladeShort,
            mat,
            mq: 60,
            aq: 50,
            out var asmItem);

        Assert.That(catalogItem, Is.Not.Null);
        Assert.That(asmOk, Is.True);
        Assert.That(catalogItem!.Parts.Count, Is.EqualTo(asmItem!.Parts.Count));
        Assert.That(catalogItem.Connections.Count, Is.EqualTo(asmItem.Connections.Count));
        Assert.That(catalogItem.Connections[0].AnchorSlotId, Is.EqualTo(asmItem.Connections[0].AnchorSlotId));
    }

    [Test]
    public void ItemGenerator_WeaponProfile_WithEmptyMaterialCandidates_GeneratesNothing()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var ownerId = EntityId.New();
        var partCandidates = WeaponPartCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            partCandidates.StructuralWeaponFrames,
            partCandidates.FinishingWeaponStriking,
            new List<DefinitionId>());
        var generator = new ItemGenerator(defs, seed: 42);
        var items = generator.Generate(ownerId, profile);
        Assert.That(items, Is.Empty);
    }

    [Test]
    public void ItemGenerator_WeaponProfile_WithRefinedMetalPool_GeneratesWeaponWithCandidateMaterial()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var ownerId = EntityId.New();
        var partCandidates = WeaponPartCandidates.FromDefinitionStore(defs);
        var materialCandidates = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            partCandidates.StructuralWeaponFrames,
            partCandidates.FinishingWeaponStriking,
            materialCandidates);
        var generator = new ItemGenerator(defs, seed: 12345);
        var generated = generator.Generate(ownerId, profile);

        Assert.That(generated, Is.Not.Empty);
        var weapon = generated[0].Item;
        var rootMat = weapon.Parts[weapon.RootPartId].MaterialId;
        Assert.That(materialCandidates.Any(c => c == rootMat), Is.True);
    }

    private sealed class CandidateOnlyDefinitionStore : IDefinitionStore
    {
        private readonly IReadOnlyList<PartDef> _parts;

        public CandidateOnlyDefinitionStore(IReadOnlyList<PartDef> parts)
        {
            _parts = parts;
        }

        public DefinitionVersion DefinitionVersion => new("test");
        public HardLimitsDef Limits => DefaultHardLimits.Create();
        public MaterialDef GetMaterial(DefinitionId id) => throw new System.NotImplementedException();
        public PartDef GetPart(DefinitionId id) => throw new System.NotImplementedException();
        public EffectDef GetEffect(DefinitionId id) => throw new System.NotImplementedException();
        public SkillDef GetSkill(DefinitionId id) => throw new System.NotImplementedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new System.NotImplementedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new System.NotImplementedException();
        public bool TryGetMaterial(DefinitionId id, out MaterialDef material) { material = default!; return false; }
        public bool TryGetPart(DefinitionId id, out PartDef part) { part = default!; return false; }
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
        public IReadOnlyList<MaterialDef> GetAllMaterials() => new[]
        {
            new MaterialDef(
                Id: new DefinitionId("mat_nosprite"),
                DisplayName: "NoSprite Metal",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(7.0, 1.0, 1.0, 1.0, 0, 0, 1.0, 0)),
            new MaterialDef(
                Id: new DefinitionId("mat_iron"),
                DisplayName: "Iron",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(7.8, 1.0, 1.0, 1.0, 0, 0, 1.0, 0),
                StructuralSwatchSprites: new[] { new SpriteRef("Images/Items/Parts/Structural/Iron") })
        };
        public IReadOnlyList<PartDef> GetAllParts() => _parts;
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => System.Linq.Enumerable.Empty<ProcessingRecipeDef>();
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new System.NotImplementedException();
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => System.Linq.Enumerable.Empty<ProcessType>();
    }
}
