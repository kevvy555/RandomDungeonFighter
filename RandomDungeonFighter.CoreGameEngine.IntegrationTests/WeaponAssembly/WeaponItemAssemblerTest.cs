using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WeaponAssembly;

[TestFixture]
public sealed class WeaponItemAssemblerTest
{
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
            new DefinitionId(WeaponPartPools.StructHandle),
            new DefinitionId(WeaponPartPools.FinishBladeShort),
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
            new DefinitionId(WeaponPartPools.StructPoleLong),
            new DefinitionId(WeaponPartPools.FinishAxeHead),
            new DefinitionId(WeaponPartPools.FinishSpearPoint),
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
            new DefinitionId(WeaponPartPools.FinishBladeShort),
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
    public void DefaultWeaponCatalog_BuildShortSword_MatchesAssemblerTopology()
    {
        var defs = CreateStubDefinitions();
        var owner = EntityId.New();
        var mat = new DefinitionId("mat_iron");

        var catalogItem = DefaultWeaponCatalog.BuildShortSword(defs, owner, mat);
        var asmOk = WeaponItemAssembler.TryBuildSingleHead(
            defs,
            owner,
            new DefinitionId(WeaponPartPools.StructHandle),
            new DefinitionId(WeaponPartPools.FinishBladeShort),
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
    public void MonsterWeaponGenerator_WithEmptyMaterialCandidates_DoesNotStoreWeapon()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var monster = new MonsterInstance { Id = EntityId.New() };
        var gen = new MonsterWeaponGenerator(defs, storage, seed: 42, weaponMaterialCandidates: new List<DefinitionId>());
        gen.GenerateAndEquip(monster);
        Assert.That(storage.GetItemsForCharacter(monster.Id), Is.Empty);
    }

    [Test]
    public void MonsterWeaponGenerator_WithRefinedMetalPool_StoresWeaponUsingCandidateMaterial()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var monster = new MonsterInstance { Id = EntityId.New() };
        var candidates = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var gen = new MonsterWeaponGenerator(defs, storage, seed: 12345, candidates);
        gen.GenerateAndEquip(monster);

        var items = storage.GetItemsForCharacter(monster.Id).ToList();
        Assert.That(items, Is.Not.Empty);
        var weapon = items[0];
        var rootMat = weapon.Parts[weapon.RootPartId].MaterialId;
        Assert.That(candidates.Any(c => c == rootMat), Is.True);
    }
}
