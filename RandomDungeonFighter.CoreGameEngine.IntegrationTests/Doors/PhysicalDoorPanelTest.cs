using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Doors;

public sealed class PhysicalDoorPanelTest
{
    [Test]
    public void PanelCollisionTracksSwingAndStoreyAcrossNegativeSegment()
    {
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(-1,0,2,0,0,0),Width=1,
            FaceDirection=CardinalDirection.North,SwingDirection=DoorSwingDirection.Left
        };
        var closed=PhysicalDoorPanel.FromDoor(door,8);
        var middle=SpatialCoordinateMath.Translate(closed.Hinge,8,.5,0,.5);
        Assert.That(closed.Overlaps(middle,.2f,8),Is.True);
        Assert.That(closed.Overlaps(SpatialCoordinateMath.Translate(middle,8,0,0,1),.2f,8),Is.False);
        door.CurrentAngleDegrees=90;
        var open=PhysicalDoorPanel.FromDoor(door,8);
        Assert.That(open.Overlaps(middle,.2f,8),Is.False);
        var manager=new DoorManager();manager.AddDoor(door);
        var newMiddle=SpatialCoordinateMath.Translate(open.Hinge,8,open.DirectionX*.5,open.DirectionY*.5,.5);
        Assert.That(PhysicalDoorCollision.IsBlocked(manager,newMiddle,.2f,8),Is.True);
        door.State=DoorState.Destroyed;
        Assert.That(PhysicalDoorCollision.IsBlocked(manager,newMiddle,.2f,8),Is.False);
    }
}
