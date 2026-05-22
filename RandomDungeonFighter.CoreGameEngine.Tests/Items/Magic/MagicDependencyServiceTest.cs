using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Magic;

[TestFixture]
public sealed class MagicDependencyServiceTest
{
    [Test]
    public void MarkMagicDependentJoint_adds_and_removes_keys()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart(root);
        item.Parts[child] = MakePart(child);
        var joint = new ConnectionInstance(root, child, AnchorKind.Major, "slot");
        item.Connections.Add(joint);

        var service = new MagicDependencyService();
        service.MarkMagicDependentJoint(item, joint, isMagicDependent: true);

        Assert.Multiple(() =>
        {
            Assert.That(item.MagicState.IsMagicDependent, Is.True);
            Assert.That(item.MagicState.MagicDependentJoints, Does.Contain(ConnectionKey.Of(joint)));
        });

        service.MarkMagicDependentJoint(item, joint, isMagicDependent: false);

        Assert.Multiple(() =>
        {
            Assert.That(item.MagicState.IsMagicDependent, Is.False);
            Assert.That(item.MagicState.MagicDependentJoints, Is.Empty);
        });
    }

    [Test]
    public void Cleanup_removes_stale_joint_keys()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart(root);
        item.Parts[child] = MakePart(child);
        var joint = new ConnectionInstance(root, child, AnchorKind.Major, "slot");
        item.Connections.Add(joint);
        item.MagicState.MagicDependentJoints.Add(ConnectionKey.Of(joint));
        item.MagicState.MagicDependentJoints.Add("stale|joint|Major|");
        item.MagicState.IsMagicDependent = true;

        new MagicDependencyService().Cleanup(item);

        Assert.Multiple(() =>
        {
            Assert.That(item.MagicState.MagicDependentJoints.Count, Is.EqualTo(1));
            Assert.That(item.MagicState.MagicDependentJoints, Does.Contain(ConnectionKey.Of(joint)));
            Assert.That(item.MagicState.IsMagicDependent, Is.True);
        });
    }

    private static ItemPartComponent MakePart(EntityId id) =>
        new(
            componentId: id,
            definitionId: new DefinitionId("part_test"),
            materialId: new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            transform: Transform3D.Identity,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
}
