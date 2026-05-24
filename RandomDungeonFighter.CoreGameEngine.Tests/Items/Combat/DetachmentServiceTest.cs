using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Combat;

[TestFixture]
public sealed class DetachmentServiceTest
{
    [Test]
    public void DetachParts_removes_root_and_downstream_children()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart(root);
        item.Parts[child] = MakePart(child);
        item.Connections.Add(new ConnectionInstance(root, child, AnchorKind.Major, "slot"));

        var service = new DetachmentService();
        var request = new DetachmentRequest(item.ItemId, new[] { child });
        var ctx = new ValidationContext(
            GameMode.PvE,
            new DefinitionVersion("v1"),
            DefaultHardLimits.Create(),
            ValidationScope.Crafting);

        var result = service.DetachParts(item, request, null!, new ValidationService(), ctx);

        Assert.Multiple(() =>
        {
            Assert.That(result.RemovedParts, Does.Contain(child));
            Assert.That(result.Item.Parts.ContainsKey(child), Is.False);
            Assert.That(result.Item.Parts.ContainsKey(root), Is.True);
            Assert.That(result.Events.Any(e => e.EventType == "PART_DETACHED"), Is.True);
        });
    }

    private static ItemPartComponent MakePart(EntityId id) =>
        new(
            id,
            new DefinitionId("part_test"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
}
