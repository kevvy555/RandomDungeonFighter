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

    [Test]
    public void OpenDoor_and_CloseDoor_update_state_and_angle()
    {
        var manager = new DoorManager();
        var door = new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(2, 3, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.East,
            State = DoorState.Closed,
        };
        manager.AddDoor(door);

        manager.OpenDoor(door.DoorId);
        Assert.That(door.State, Is.EqualTo(DoorState.Opening).Or.EqualTo(DoorState.Open));

        manager.SetDoorAngle(door.DoorId, 90f);
        Assert.That(door.CurrentAngleDegrees, Is.EqualTo(90f).Within(0.1f));

        manager.CloseDoor(door.DoorId);
        Assert.That(door.State, Is.EqualTo(DoorState.Closing).Or.EqualTo(DoorState.Closed));
    }

    [Test]
    public void IsDoorBlockingMovement_closed_door_blocks_registered_tile()
    {
        var manager = new DoorManager();
        var door = new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(5, 5, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.North,
            State = DoorState.Closed,
        };
        manager.AddDoor(door);

        Assert.That(manager.IsDoorBlockingMovement(5, 5, 0), Is.True);
        Assert.That(manager.IsClosedDoorAt(5, 5, 0), Is.True);
    }

    [Test]
    public void IsDoorBlockingLos_open_door_does_not_block()
    {
        var manager = new DoorManager();
        var door = new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(1, 1, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.West,
            State = DoorState.Open,
            CurrentAngleDegrees = 85f,
        };
        manager.AddDoor(door);

        Assert.That(manager.IsDoorBlockingLos(1, 1, 0), Is.False);
    }

    [Test]
    public void UpdateSwingAnimations_advances_opening_door_toward_target()
    {
        var manager = new DoorManager();
        var door = new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(0, 0, 0), LocalPosition.Zero),
            Width = 1,
            FaceDirection = CardinalDirection.South,
            State = DoorState.Opening,
            CurrentAngleDegrees = 0f,
            TargetAngleDegrees = 90f,
        };
        manager.AddDoor(door);

        manager.UpdateSwingAnimations(0.5f);

        Assert.That(door.CurrentAngleDegrees, Is.GreaterThan(0f));
    }
}
