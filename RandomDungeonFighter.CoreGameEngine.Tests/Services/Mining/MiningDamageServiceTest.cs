using System.IO;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningDamageServiceTest
{
    private static GameDefinitionStore CreateStore()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-mine-svc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void Starter_pick_small_str50_iron_ore_throughput_is_at_or_below_design_cap()
    {
        var store = CreateStore();
        var mining = new MiningDamageService(store, new DerivedStatsService(new MaterialAggregationService()));
        var weapon = StarterLoadoutItems.BuildStarterMiningPickSmall(store, EntityId.New());
        Assert.That(weapon, Is.Not.Null);

        var wielder = new MinimalCreatureStats(EntityId.New()) { Strength = 50.0 };
        var throughput = ComputeThroughputKgPerMinute(
            mining, weapon!, wielder, new DefinitionId("mat_iron_ore"), store);

        Assert.That(throughput, Is.LessThanOrEqualTo(0.5).Within(0.001),
            $"Expected starter pick throughput <= 0.5 kg/min, was {throughput:F3}.");
        Assert.That(throughput, Is.GreaterThan(0.1),
            "Throughput should remain meaningfully above zero.");
    }

    [Test]
    public void Granite_ore_resistance_exceeds_dirt()
    {
        var store = CreateStore();
        var mining = new MiningDamageService(store, new DerivedStatsService(new MaterialAggregationService()));
        var rGranite = mining.ComputeOreResistance(new DefinitionId("mat_granite"));
        var rDirt = mining.ComputeOreResistance(new DefinitionId("mat_dirt"));
        Assert.That(rGranite, Is.GreaterThan(rDirt));
    }

    private static double ComputeThroughputKgPerMinute(
        MiningDamageService mining,
        ItemInstance weapon,
        ICreatureStats wielder,
        DefinitionId oreMaterialId,
        GameDefinitionStore store)
    {
        var damagePerSwing = mining.ComputeSwingDamage(weapon, wielder);
        var intervalSec = mining.ComputeSwingInterval(weapon, wielder);
        var oreResistance = mining.ComputeOreResistance(oreMaterialId);
        var oreDensity = store.GetMaterial(oreMaterialId).BaseProps.Density;
        var massPerSwingKg = (damagePerSwing / oreResistance)
            * WorldLayoutConstants.VoxelVolumeCubicMetres
            * oreDensity;
        return massPerSwingKg * (60.0 / Math.Max(0.001, intervalSec));
    }
}
