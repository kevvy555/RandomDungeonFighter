using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Crafting;

[TestFixture]
public sealed class AssemblyGraphUtilsTest
{
    [Test]
    public void ReachableFromRootMajor_includes_root_and_child()
    {
        var item = CreateChainItem();

        var reachable = AssemblyGraphUtils.ReachableFromRootMajor(item);

        Assert.That(reachable, Has.Count.EqualTo(2));
        Assert.That(reachable, Does.Contain(item.RootPartId));
    }

    [Test]
    public void RemoveDetachedParts_removes_unconnected_part()
    {
        var item = CreateChainItem();
        var orphanId = EntityId.New();
        item.Parts[orphanId] = MakePart();

        var removed = AssemblyGraphUtils.RemoveDetachedParts(item);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Does.Contain(orphanId));
            Assert.That(item.Parts, Does.Not.ContainKey(orphanId));
        });
    }

    [Test]
    public void ComputeMaxDepthMajor_single_part_is_zero()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart();

        Assert.That(AssemblyGraphUtils.ComputeMaxDepthMajor(item), Is.EqualTo(0));
    }

    private static ItemInstance CreateChainItem()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart();
        item.Parts[child] = MakePart();
        item.Connections.Add(new ConnectionInstance(root, child, AnchorKind.Major, null));
        return item;
    }

    private static ItemPartComponent MakePart() =>
        new(
            componentId: EntityId.New(),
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
