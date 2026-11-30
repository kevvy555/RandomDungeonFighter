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
    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.West)]
    public void FaceSideUsesLocalPrecisionAtDistantCoordinates(CardinalDirection face)
    {
        const int size=8;
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(100000000000L,-100000000000L,2,0,0,0),
            Width=1,FaceDirection=face
        };
        var center=VoxelAddress.FromAbsolute(door.AbsX,door.AbsY,door.AbsZ,size).Center;
        var (nx,ny)=DoorSwingCalculator.GetFaceNormal(face);
        var a=SpatialCoordinateMath.Translate(center,size,-nx*.25,-ny*.25,0);
        var b=SpatialCoordinateMath.Translate(center,size,nx*.25,ny*.25,0);
        Assert.That(DoorSwingCalculator.IsPlayerOnFaceSide(door,a,size),Is.True);
        Assert.That(DoorSwingCalculator.IsPlayerOnFaceSide(door,b,size),Is.False);
    }

    [TestCase(CardinalDirection.North)]
    [TestCase(CardinalDirection.South)]
    [TestCase(CardinalDirection.East)]
    [TestCase(CardinalDirection.West)]
    public void EvenWidthPanelCoversRegisteredSpanAndKeepsHingeWhenSideChanges(CardinalDirection face)
    {
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(-8,-8,0,0,0,0),Width=2,FaceDirection=face,
            SwingDirection=DoorSwingDirection.Left
        };
        var panel=PhysicalDoorPanel.FromDoor(door,8);
        var (nx,ny)=DoorSwingCalculator.GetFaceNormal(face);
        foreach(var (x,y) in DoorSwingCalculator.GetDoorwayTiles(door))
        {
            var center=VoxelAddress.FromAbsolute(x,y,0,8).Center;
            var point=SpatialCoordinateMath.Translate(center,8,-nx*.5,-ny*.5,0);
            Assert.That(panel.Overlaps(point,.01f,8),Is.True);
        }
        door.SwingDirection=DoorSwingDirection.Right;
        Assert.That(PhysicalDoorPanel.FromDoor(door,8).Hinge,Is.EqualTo(panel.Hinge));
    }

    [Test]
    public void PairedLeavesMeetAtSharedClosedEdgeAndSwingToSameSide()
    {
        var a=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(-2,0,0,0,0,0),Width=2,
            FaceDirection=CardinalDirection.North,HingeSide=DoorHingeSide.Left,
            SwingDirection=DoorSwingDirection.Left
        };
        var b=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(0,0,0,0,0,0),Width=2,
            FaceDirection=CardinalDirection.North,HingeSide=DoorHingeSide.Right,
            SwingDirection=DoorSwingDirection.Left
        };
        var first=PhysicalDoorPanel.FromDoor(a,8);
        var second=PhysicalDoorPanel.FromDoor(b,8);
        Assert.That(SpatialCoordinateMath.Translate(first.Hinge,8,first.DirectionX*2,first.DirectionY*2,0),
            Is.EqualTo(SpatialCoordinateMath.Translate(second.Hinge,8,second.DirectionX*2,second.DirectionY*2,0)));
        Assert.That(PhysicalDoorPanel.FromDoor(a,8,90).DirectionY,Is.EqualTo(-1).Within(.001));
        Assert.That(PhysicalDoorPanel.FromDoor(b,8,90).DirectionY,Is.EqualTo(-1).Within(.001));
        var layout=new SphereDungeonLayout.DoorInfo(0,-1,0,4,CardinalDirection.North,0);
        Assert.That(DoorSwingCalculator.MatchesLayoutDoor(a,layout),Is.True);
        Assert.That(DoorSwingCalculator.MatchesLayoutDoor(b,layout),Is.True);
    }

    [Test]
    public void DestructionCleansDoorwayOnceEvenWhenDamageAlreadyDestroyedLeaf()
    {
        var body=new CelestialBodyState();
        body.SetDoor(0,0,0);
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(0,0,0,0,0,0),Width=1,
            FaceDirection=CardinalDirection.North,Durability=1,MaxDurability=1,
            MaterialId=new DefinitionId("mat_iron")
        };
        body.Doors.AddDoor(door);
        door.ApplyDamage(1);
        Assert.That(body.Doors.DestroyDoor(door.DoorId,body),Is.EqualTo(door.MaterialId));
        Assert.That(body.IsCorridor(0,0,0),Is.True);
        Assert.That(body.IsDug(0,0,0),Is.True);
        Assert.That(body.Doors.DestroyDoor(door.DoorId,body),Is.Null);
        Assert.That(body.Doors.GetDoorAt(0,0,0),Is.Null);
    }
}
