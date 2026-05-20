using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public class WorldDropServiceTest
{
    [Test]
    public void DropItem_CreatesPlacedObjectWithResolvedLocation()
    {
        var chunks = new List<ResourceChunkEntity>();
        var placedObjects = new List<PlacedObject>();
        var svc = new WorldDropService(
            chunks,
            placedObjects,
            ballisticResolver: (x, y, depth, dungeon) => new DropLocation(x + 2f, y + 3f, depth + 1, dungeon + 1));

        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            EntityId.New(),
            EntityId.New())
        {
            Name = "Test Sword"
        };

        var actor = new DropActorContext(10f, 20f, 2, 0, "player", PlacedLocationContext.Surface);
        var placed = svc.DropItem(item, actor, DropPlacementMode.BallisticLanding);

        Assert.That(placedObjects, Has.Count.EqualTo(1));
        Assert.That(placed.LinkedItemId, Is.EqualTo(item.ItemId));
        Assert.That(placed.Category.HasFlag(PlacedObjectCategory.Item), Is.True);
        Assert.That(placed.Location, Is.EqualTo(PlacedLocationContext.Surface));
        Assert.That(placed.Position.X, Is.EqualTo(12f));
        Assert.That(placed.Position.Y, Is.EqualTo(23f));
        Assert.That(placed.DepthLevel, Is.EqualTo(3));
        Assert.That(placed.DisplayName, Is.EqualTo("Test Sword"));
    }

    [Test]
    public void DropBodyPart_CreatesPlacedObjectBodyPartRecord()
    {
        var svc = new WorldDropService(
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());

        var actor = new DropActorContext(44f, 33f, 5, 2, "orc");
        var placed = svc.DropBodyPart(
            global::RandomDungeonFighter.CoreGameEngine.Physical.Components.BodyPartType.UpperArm,
            2.5,
            new DefinitionId("orc"),
            new DefinitionId("mat_flesh"),
            actor);

        Assert.That(placed.Category.HasFlag(PlacedObjectCategory.BodyPart), Is.True);
        Assert.That(placed.DepthLevel, Is.EqualTo(5));
        Assert.That(placed.DungeonIndex, Is.EqualTo(2));
        Assert.That(placed.Position.X, Is.EqualTo(44f));
        Assert.That(placed.Position.Y, Is.EqualTo(33f));
        Assert.That(placed.PartType, Is.EqualTo("UpperArm"));
        Assert.That(placed.SpeciesId.Value, Is.EqualTo("orc"));
        Assert.That(placed.MaterialId.Value, Is.EqualTo("mat_flesh"));
    }

    [Test]
    public void DropItem_WithScatterResolver_OffsetsFromActorCenter()
    {
        var placedObjects = new List<PlacedObject>();
        var svc = new WorldDropService(
            new List<ResourceChunkEntity>(),
            placedObjects,
            scatterAroundOrigin: (_, _, _, _) => (99f, 88f));

        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("1"),
            EntityId.New(),
            EntityId.New());
        var actor = new DropActorContext(10f, 20f, 0, 0, "player");
        var placed = svc.DropItem(item, actor);

        Assert.That(placed.Position.X, Is.EqualTo(99f));
        Assert.That(placed.Position.Y, Is.EqualTo(88f));
    }

    [Test]
    public void DropResourceChunk_UsesWorldAbsZForChunkPosition()
    {
        var chunks = new List<ResourceChunkEntity>();
        var svc = new WorldDropService(chunks, new List<PlacedObject>());
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"),
            0.1, 0.1, 0.1,
            0.9, 1.0);

        var actor = new DropActorContext(5f, 6f, 2, 0, "player", PlacedLocationContext.Dungeon, WorldAbsZ: 48);
        svc.DropResourceChunk(chunk, actor);

        Assert.That(chunk.Z, Is.EqualTo(48));
        Assert.That(chunk.X, Is.EqualTo(5f).Within(0.001f));
        Assert.That(chunk.Y, Is.EqualTo(6f).Within(0.001f));
        Assert.That(chunks, Has.Count.EqualTo(1));
    }
}
