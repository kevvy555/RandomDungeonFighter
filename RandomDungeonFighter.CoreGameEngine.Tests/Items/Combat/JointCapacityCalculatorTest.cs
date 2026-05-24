using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Combat;

[TestFixture]
public sealed class JointCapacityCalculatorTest
{
    [Test]
    public void ComputeCapacity_returns_positive_value_for_valid_joint()
    {
        var defs = StubDefinitions.CreateStore();
        var materials = new MaterialAggregationService();
        var sut = new JointCapacityCalculator(materials);
        var (item, _, headId) = BuildPickaxe(defs);
        var joint = item.Connections.First(c => c.ChildPartId.Equals(headId));

        var capacity = sut.ComputeCapacity(item, joint, defs);

        Assert.That(capacity, Is.GreaterThan(0));
        Assert.That(capacity, Is.LessThanOrEqualTo(defs.Limits.MaxStress));
    }

    [Test]
    public void IsJointOverCapacity_false_when_no_stress_accumulated()
    {
        var defs = StubDefinitions.CreateStore();
        var sut = new JointCapacityCalculator(new MaterialAggregationService());
        var (item, _, headId) = BuildPickaxe(defs);
        var joint = item.Connections.First(c => c.ChildPartId.Equals(headId));
        var capacity = sut.ComputeCapacity(item, joint, defs);

        Assert.That(sut.IsJointOverCapacity(item, joint, defs, capacity), Is.False);
    }

    [Test]
    public void IsJointOverCapacity_true_when_stress_meets_capacity()
    {
        var defs = StubDefinitions.CreateStore();
        var sut = new JointCapacityCalculator(new MaterialAggregationService());
        var (item, _, headId) = BuildPickaxe(defs);
        var joint = item.Connections.First(c => c.ChildPartId.Equals(headId));
        var capacity = sut.ComputeCapacity(item, joint, defs);
        var key = ConnectionKey.Of(joint);
        item.StressState.ConnectionStress[key] = capacity;

        Assert.That(sut.IsJointOverCapacity(item, joint, defs, capacity), Is.True);
    }

    private static (ItemInstance item, EntityId rootId, EntityId headId) BuildPickaxe(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var headId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("struct_handle"), new DefinitionId("mat_wood_oak"),
            mq: 50, aq: 50, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.1, 0.1, 0.1);

        item.Parts[headId] = new ItemPartComponent(
            headId, new DefinitionId("finish_blade_short"), new DefinitionId("mat_iron"),
            mq: 50, aq: 50, new Transform3D(0, 1, 0, 0, 1, 1, 1),
            new DurabilityState(1), new InstabilityState(0), 0.1, 0.1, 0.1);

        item.Connections.Add(new ConnectionInstance(rootId, headId, AnchorKind.Major, "slot0"));
        return (item, rootId, headId);
    }
}
