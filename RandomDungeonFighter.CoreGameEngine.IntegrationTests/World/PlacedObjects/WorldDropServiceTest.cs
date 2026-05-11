using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public class WorldDropServiceTest
{
    [Test]
    public void DropItem_AttachesItemAndWritesResolvedLocation()
    {
        var droppedItems = new List<DroppedItemEntity>();
        var chunks = new List<ResourceChunkEntity>();
        var placedObjects = new List<PlacedObject>();
        var svc = new WorldDropService(
            droppedItems,
            chunks,
            placedObjects,
            ballisticResolver: (x, y, depth, dungeon) => new DropLocation(x + 2f, y + 3f, depth + 1, dungeon + 1));

        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            EntityId.New(),
            EntityId.New());

        var actor = new DropActorContext(10f, 20f, 2, 0, "player");
        var dropped = svc.DropItem(item, actor, DropPlacementMode.BallisticLanding);

        Assert.That(droppedItems, Has.Count.EqualTo(1));
        Assert.That(dropped.Item, Is.SameAs(item));
        Assert.That(dropped.X, Is.EqualTo(12f));
        Assert.That(dropped.Y, Is.EqualTo(23f));
        Assert.That(dropped.DepthLevel, Is.EqualTo(3));
    }

    [Test]
    public void DropBodyPart_CreatesPlacedObjectBodyPartRecord()
    {
        var svc = new WorldDropService(
            new List<DroppedItemEntity>(),
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());

        var actor = new DropActorContext(44f, 33f, 5, 2, "orc");
        var placed = svc.DropBodyPart(
            global::RandomDungeonFighter.CoreGameEngine.Physical.Components.BodyPartType.UpperArm,
            2.5,
            new DefinitionId("orc"),
            actor);

        Assert.That(placed.Category.HasFlag(PlacedObjectCategory.BodyPart), Is.True);
        Assert.That(placed.DepthLevel, Is.EqualTo(5));
        Assert.That(placed.DungeonIndex, Is.EqualTo(2));
        Assert.That(placed.Position.X, Is.EqualTo(44f));
        Assert.That(placed.Position.Y, Is.EqualTo(33f));
        Assert.That(placed.PartType, Is.EqualTo("UpperArm"));
    }
}
