using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class DetachCascadeServiceTest
{
    [Test]
    public void Resolve_overstressed_joint_detaches_child_and_emits_cascade_events()
    {
        var defs = StubDefinitions.CreateStore();
        var (item, _, childId) = BuildTwoPartItem(defs);
        var joint = item.Connections[0];
        var key = ConnectionKey.Of(joint);
        var capacity = new JointCapacityCalculator(new MaterialAggregationService())
            .ComputeCapacity(item, joint, defs);
        item.StressState.ConnectionStress[key] = capacity * 2;

        var service = new DetachCascadeService(
            new MaterialAggregationService(),
            new DetachmentService(),
            new ValidationService());

        var result = service.Resolve(item, defs, defs.Limits);

        Assert.Multiple(() =>
        {
            Assert.That(result.DetachedPartRoots, Does.Contain(childId));
            Assert.That(result.Events.Any(e => e.EventType == "CASCADE_ITERATION"), Is.True);
            Assert.That(result.Events.Any(e => e.EventType == "CASCADE_COMPLETE"), Is.True);
            Assert.That(result.UpdatedItem.Parts.ContainsKey(childId), Is.False);
        });
    }

    [Test]
    public void Resolve_healthy_joints_returns_unchanged_item()
    {
        var defs = StubDefinitions.CreateStore();
        var (item, _, _) = BuildTwoPartItem(defs);
        var service = new DetachCascadeService(
            new MaterialAggregationService(),
            new DetachmentService(),
            new ValidationService());

        var result = service.Resolve(item, defs, defs.Limits);

        Assert.Multiple(() =>
        {
            Assert.That(result.DetachedPartRoots, Is.Empty);
            Assert.That(result.UpdatedItem.Parts.Count, Is.EqualTo(2));
        });
    }

    private static (ItemInstance item, EntityId rootId, EntityId childId) BuildTwoPartItem(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var childId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_haft_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.1);

        item.Parts[childId] = new ItemPartComponent(
            childId,
            new DefinitionId("finish_pick_head_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            new Transform3D(0, 0.1, 0, 0, 1, 1, 1),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.1);

        item.Connections.Add(new ConnectionInstance(rootId, childId, AnchorKind.Major, "slot0"));
        return (item, rootId, childId);
    }
}
