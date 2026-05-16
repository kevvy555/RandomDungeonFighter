using System;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures;

[TestFixture]
public sealed class StarterLoadoutItemsTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-starter-loadout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, "{\"Version\":1,\"Parts\":[]}");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void BuildStarterMiningPick_produces_mithril_great_haft_pick_with_display_name()
    {
        var defs = CreateStubDefinitions();
        var ownerId = EntityId.New();

        var item = StarterLoadoutItems.BuildStarterMiningPickSmall(defs, ownerId);

        Assert.That(item, Is.Not.Null);
        Assert.That(item!.OwnerCharacterId, Is.EqualTo(ownerId));
        Assert.That(item.Name, Is.EqualTo(StarterLoadoutItems.StarterMiningPickDisplayNameSmall));

        var defIds = item.Parts.Values.Select(p => p.DefinitionId.Value).ToHashSet(StringComparer.Ordinal);
        Assert.That(defIds, Does.Contain(StarterLoadoutItems.StarterMiningPickStructPartHaftSmallId));
        Assert.That(defIds, Does.Contain(StarterLoadoutItems.StarterMiningPickFinishPartIdSmall));

        var matId = new DefinitionId(StarterLoadoutItems.StarterMiningPickMaterialId);
        foreach (var part in item.Parts.Values)
            Assert.That(part.MaterialId, Is.EqualTo(matId));
    }
}