using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Doors;

[TestFixture]
public sealed class DoorSwingCalculatorTest
{
    [Test]
    public void GetHingePosition_north_facing_width3_swing_left_offsets_perpendicular_axis()
    {
        var door = CreateDoor(10, 20, CardinalDirection.North, width: 3, DoorSwingDirection.Left);

        var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);

        Assert.Multiple(() =>
        {
            Assert.That(hx, Is.EqualTo(9));
            Assert.That(hy, Is.EqualTo(20));
        });
    }

    [Test]
    public void GetBlockedTiles_closed_door_includes_doorway_tiles()
    {
        var door = CreateDoor(5, 5, CardinalDirection.East, width: 1, DoorSwingDirection.Right);
        door.CurrentAngleDegrees = 0;

        var blocked = DoorSwingCalculator.GetBlockedTiles(door);

        Assert.That(blocked, Is.Not.Empty);
        Assert.That(blocked, Does.Contain((5L, 5L)));
    }

    [Test]
    public void GetBlockedTiles_destroyed_door_returns_empty()
    {
        var door = CreateDoor(1, 1, CardinalDirection.South, width: 1, DoorSwingDirection.Left);
        door.State = DoorState.Destroyed;

        var blocked = DoorSwingCalculator.GetBlockedTiles(door);

        Assert.That(blocked, Is.Empty);
    }

    [Test]
    public void GetBlockedTiles_partially_open_differs_from_closed_doorway()
    {
        var door = CreateDoor(8, 8, CardinalDirection.North, width: 2, DoorSwingDirection.Right);
        door.CurrentAngleDegrees = 45f;

        var closed = DoorSwingCalculator.GetBlockedTiles(CreateDoor(8, 8, CardinalDirection.North, 2, DoorSwingDirection.Right));
        var open = DoorSwingCalculator.GetBlockedTiles(door);

        Assert.That(open, Is.Not.Empty);
        Assert.That(open, Is.Not.EqualTo(closed));
    }

    [Test]
    public void AddBlockedTiles_accumulates_into_existing_set()
    {
        var door = CreateDoor(2, 2, CardinalDirection.West, width: 1, DoorSwingDirection.Left);
        var target = new HashSet<(long X, long Y)>();

        DoorSwingCalculator.AddBlockedTiles(door, target);

        Assert.That(target, Is.Not.Empty);
    }

    [Test]
    public void GetHingePosition_east_facing_swing_right_offsets_along_y()
    {
        var door = CreateDoor(5, 10, CardinalDirection.East, width: 3, DoorSwingDirection.Right);

        var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);

        Assert.Multiple(() =>
        {
            Assert.That(hx, Is.EqualTo(5));
            Assert.That(hy, Is.EqualTo(11));
        });
    }

    private static DoorInstance CreateDoor(
        long x, long y,
        CardinalDirection face,
        int width,
        DoorSwingDirection swing)
    {
        return new DoorInstance(EntityId.New())
        {
            Position = new SpatialCoordinate(new SegmentAddress(x, y, 0), LocalPosition.Zero),
            Width = width,
            FaceDirection = face,
            SwingDirection = swing,
            CurrentAngleDegrees = 0,
        };
    }
}
