using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Derived;

[TestFixture]
public sealed class DerivedStatsServiceTest
{
    [Test]
    public void ComputeItem_returns_positive_mass_and_damage()
    {
        var defs = StubDefinitions.CreateStore();
        var materials = new MaterialAggregationService();
        var sut = new DerivedStatsService(materials);
        var item = BuildSimpleWeapon(defs);
        var wielder = new MinimalCreatureStats(EntityId.New()) { Strength = 50 };

        var stats = sut.ComputeItem(item, wielder, defs);

        Assert.Multiple(() =>
        {
            Assert.That(stats.TotalMass, Is.GreaterThan(0));
            Assert.That(stats.DamagePotential, Is.GreaterThan(0));
            Assert.That(stats.ComplexityScore, Is.GreaterThanOrEqualTo(0));
        });
    }

    private static ItemInstance BuildSimpleWeapon(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("finish_blade_short"), new DefinitionId("mat_iron"),
            mq: 60, aq: 60, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.2, 0.05, 0.02);
        return item;
    }
}
