using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Crafting;

[TestFixture]
public sealed class DetachmentExtractionServiceTest
{
    [Test]
    public void ExtractComponentAsNewItem_creates_detached_sub_item()
    {
        var root = EntityId.New();
        var child = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = MakePart();
        item.Parts[child] = MakePart();
        item.Connections.Add(new ConnectionInstance(root, child, AnchorKind.Major, "slot"));

        var service = new DetachmentExtractionService();
        var result = service.ExtractComponentAsNewItem(item, child);

        Assert.Multiple(() =>
        {
            Assert.That(result.NewDetachedItem, Is.Not.Null);
            Assert.That(result.NewDetachedItem!.RootPartId, Is.EqualTo(child));
            Assert.That(result.ExtractedPartIds, Does.Contain(child));
        });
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
