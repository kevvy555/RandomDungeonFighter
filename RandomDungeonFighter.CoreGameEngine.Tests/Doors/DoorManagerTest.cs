using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Doors;

[TestFixture]
public sealed class DoorManagerTest
{
    [Test]
    public void AddDoor_registers_instance_for_spatial_lookup()
    {
        var manager = new DoorManager();
        var door = new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(4, 4, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.North,
        };

        manager.AddDoor(door);

        Assert.Multiple(() =>
        {
            Assert.That(manager.Doors, Does.ContainKey(door.DoorId));
            Assert.That(manager.GetDoorAt(4, 4, 0), Is.SameAs(door));
        });
    }

    [Test]
    public void ClearDirty_clears_dirty_flag()
    {
        var manager = new DoorManager();
        manager.AddDoor(new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(0, 0, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.West,
        });

        manager.ClearDirty();

        Assert.That(manager.IsDirty, Is.False);
    }
}
