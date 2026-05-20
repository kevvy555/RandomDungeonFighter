using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public sealed class WorldDropServiceSalvageBatchTest
{
    [Test]
    public void DropSalvageItem_distinct_contexts_place_at_distinct_positions()
    {
        var placed = new List<PlacedObject>();
        var svc = new WorldDropService(new List<ResourceChunkEntity>(), placed);

        var itemA = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New())
        {
            Name = "Part A",
            LifecycleState = ItemLifecycleState.Finalized
        };
        var itemB = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New())
        {
            Name = "Part B",
            LifecycleState = ItemLifecycleState.Finalized
        };

        svc.DropSalvageItem(itemA, new DropActorContext(10f, 20f, 0, 0, "player"));
        svc.DropSalvageItem(itemB, new DropActorContext(11.2f, 21.3f, 0, 0, "player"));

        Assert.That(placed, Has.Count.EqualTo(2));
        var distinctPosition = placed[0].Position.X != placed[1].Position.X
            || placed[0].Position.Y != placed[1].Position.Y;
        Assert.That(distinctPosition, Is.True);
    }
}
