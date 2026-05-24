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
public sealed class AssemblyAnalysisServiceTest
{
    [Test]
    public void Analyze_returns_structural_and_magic_estimates()
    {
        var defs = StubDefinitions.CreateStore();
        var materials = new MaterialAggregationService();
        var sut = new AssemblyAnalysisService(materials);
        var item = BuildSimpleWeapon(defs);
        var wielder = new MinimalCreatureStats(EntityId.New()) { Strength = 40 };

        var result = sut.Analyze(item, wielder, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.PhysicalTolerance, Is.GreaterThan(0));
            Assert.That(result.StressRating, Is.Not.Empty);
            Assert.That(result.InstabilityRating, Is.Not.Empty);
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
