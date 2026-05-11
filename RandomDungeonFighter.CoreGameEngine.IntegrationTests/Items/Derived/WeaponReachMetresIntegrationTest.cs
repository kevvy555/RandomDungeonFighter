using System.IO;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Derived;

[TestFixture]
public sealed class WeaponReachMetresIntegrationTest
{
    [Test]
    public void DerivedStats_HandleAndShortBlade_ReachMatchesMetreHeightsOverMetresPerTile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-reach-metres-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        var defs = new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());

        var owner = EntityId.New();
        var mat = new DefinitionId("mat_iron");
        var ok = WeaponItemAssembler.TryBuildSingleHead(
            defs,
            owner,
            new DefinitionId("struct_handle"),
            new DefinitionId("finish_blade_short"),
            mat,
            mq: 60,
            aq: 50,
            out var item);
        Assert.That(ok, Is.True);
        Assert.That(item, Is.Not.Null);

        var handle = partSvc.GetPartById("struct_handle")!;
        var blade = partSvc.GetPartById("finish_blade_short")!;
        var expectedMetres = handle.DefaultHeight + blade.DefaultHeight;
        var expectedTiles = expectedMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;

        var derived = new DerivedStatsService(new MaterialAggregationService()).ComputeItem(item!, wielder: null, defs);
        Assert.That(derived.WeaponReachTiles, Is.EqualTo(expectedTiles).Within(1e-9));
    }
}
