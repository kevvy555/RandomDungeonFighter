using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Combat;

[TestFixture]
public sealed class DurabilityServiceTest
{
    [Test]
    public void ApplyWear_reduces_contact_part_durability()
    {
        var defs = StubDefinitions.CreateStore();
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.4,
            depth: 0.01);

        var service = new DurabilityService(new MaterialAggregationService());
        var before = item.Parts[root].Durability.Current01;

        var result = service.ApplyWear(
            item,
            new DurabilityWearRequest(root, ImpactSeverity: 1.0, TargetHardness: 50, ContactSelectionRoll: 0),
            defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.PartChanges, Is.Not.Empty);
            Assert.That(item.Parts[root].Durability.Current01, Is.LessThan(before));
            Assert.That(result.OverallConditionAfter, Is.LessThanOrEqualTo(result.OverallConditionBefore));
        });
    }

    [Test]
    public void ApplyWear_unknown_contact_part_is_no_op()
    {
        var defs = StubDefinitions.CreateStore();
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(0.8),
            new InstabilityState(0),
            width: 0.1,
            height: 0.4,
            depth: 0.01);

        var service = new DurabilityService(new MaterialAggregationService());
        var missing = EntityId.New();
        var result = service.ApplyWear(
            item,
            new DurabilityWearRequest(missing, 1.0, 50, ContactSelectionRoll: 0),
            defs);

        Assert.That(result.PartChanges, Is.Empty);
    }
}
