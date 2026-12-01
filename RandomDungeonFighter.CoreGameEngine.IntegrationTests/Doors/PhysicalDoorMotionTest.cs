using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Doors;

public sealed class PhysicalDoorMotionTest
{
    private const int Size=8;
    private static DoorInstance Leaf(long x=0,DoorHingeSide hinge=DoorHingeSide.Left,
        EntityId? id=null,EntityId? pair=null,bool locked=false,bool twoWay=true)
        =>new(id??EntityId.New())
        {
            Position=new SpatialCoordinate(x,0,0,0,0,0),Width=1,
            FaceDirection=CardinalDirection.North,HingeSide=hinge,
            SwingDirection=DoorSwingDirection.Left,MaxSwingDegrees=90,
            IsDoubleLeaf=pair.HasValue,PairedDoorId=pair,IsLocked=locked,IsTwoWaySwing=twoWay
        };

    private static (CelestialBodyState Body,WorldVolumeQueries World) Fixture()
    {
        var body=new CelestialBodyState();
        for(var y=-3;y<=3;y++)
        for(var x=-3;x<=3;x++)body.SetRoom(x,y,0);
        var sphere=new SphereRegionShape(0,0,0,4);
        return (body,new WorldVolumeQueries(Size,a=>new CelestialSegmentVolume(a,Size,sphere,body)));
    }

    [Test]
    public void OpeningStopsAtActorAndResumesAfterActorMoves()
    {
        var (body,world)=Fixture();
        var door=Leaf();body.Doors.AddDoor(door);
        body.Doors.OpenDoor(door.DoorId);
        var blocked=VoxelAddress.FromAbsolute(0,0,0,Size).Center;
        var motion=new PhysicalDoorMotion(world,body);
        motion.Advance(2,blocked,.25f);
        Assert.That(door.CurrentAngleDegrees,Is.LessThan(90));
        Assert.That(door.State,Is.EqualTo(DoorState.Opening));
        motion.Advance(2,VoxelAddress.FromAbsolute(3,3,0,Size).Center,.25f);
        Assert.That(door.CurrentAngleDegrees,Is.EqualTo(90).Within(.001));
        Assert.That(door.State,Is.EqualTo(DoorState.Open));
    }

    [Test]
    public void LockedAndWrongSidePushCannotMoveDoor()
    {
        var (body,world)=Fixture();
        var locked=Leaf(locked:true);body.Doors.AddDoor(locked);
        var player=VoxelAddress.FromAbsolute(0,1,0,Size).Center;
        var motion=new PhysicalDoorMotion(world,body);
        Assert.That(motion.TryPush(locked,player,.25f,1),Is.False);
        var oneWay=Leaf(twoWay:false);body.Doors.AddDoor(oneWay);
        Assert.That(motion.TryPush(oneWay,VoxelAddress.FromAbsolute(0,-1,0,Size).Center,.25f,1),Is.False);
        Assert.That(locked.CurrentAngleDegrees,Is.Zero);
        Assert.That(oneWay.CurrentAngleDegrees,Is.Zero);
    }

    [Test]
    public void PairedLeavesStopTogetherAndResumeTogether()
    {
        var manager=new DoorManager();
        var a=EntityId.New();var b=EntityId.New();
        var left=Leaf(-1,DoorHingeSide.Left,a,b);
        var right=Leaf(0,DoorHingeSide.Right,b,a);
        manager.AddDoor(left);manager.AddDoor(right);
        manager.OpenDoor(a);
        manager.UpdatePhysicalSwingAnimations(2,(leaf,angle)=>leaf!=right||angle<30);
        Assert.That(left.CurrentAngleDegrees,Is.EqualTo(right.CurrentAngleDegrees));
        Assert.That(left.CurrentAngleDegrees,Is.InRange(1,30));
        manager.UpdatePhysicalSwingAnimations(2,(_,_)=>true);
        Assert.That(left.State,Is.EqualTo(DoorState.Open));
        Assert.That(right.State,Is.EqualTo(DoorState.Open));
        manager.CloseDoor(b);
        manager.UpdatePhysicalSwingAnimations(2,(_,_)=>true);
        Assert.That(left.State,Is.EqualTo(DoorState.Closed));
        Assert.That(right.State,Is.EqualTo(DoorState.Closed));
    }

    [Test]
    public void PartialPushHoldsUntilExplicitRetreatThenCloses()
    {
        var manager=new DoorManager();var door=Leaf();manager.AddDoor(door);
        var angle=manager.PushPhysicalDoor(door.DoorId,30,(_,_)=>true);
        Assert.That(angle,Is.EqualTo(30).Within(.001));
        manager.UpdatePhysicalSwingAnimations(1,(_,_)=>true);
        Assert.That(door.CurrentAngleDegrees,Is.EqualTo(30).Within(.001));
        manager.CloseDoor(door.DoorId);
        manager.UpdatePhysicalSwingAnimations(1,(_,_)=>true);
        Assert.That(door.State,Is.EqualTo(DoorState.Closed));
    }

    [Test]
    public void ClickOpeningDoesNotReviveDestroyedMate()
    {
        var manager=new DoorManager();var a=EntityId.New();var b=EntityId.New();
        var left=Leaf(-1,DoorHingeSide.Left,a,b);var right=Leaf(0,DoorHingeSide.Right,b,a);
        manager.AddDoor(left);manager.AddDoor(right);right.State=DoorState.Destroyed;
        manager.OpenDoor(a);
        manager.UpdatePhysicalSwingAnimations(2,(_,_)=>true);
        Assert.That(left.State,Is.EqualTo(DoorState.Open));
        Assert.That(right.State,Is.EqualTo(DoorState.Destroyed));
    }

    [Test]
    public void SharedKeyUnlocksBothLeavesWithoutOpeningEither()
    {
        var manager=new DoorManager();var a=EntityId.New();var b=EntityId.New();var key=EntityId.New();
        var left=Leaf(-1,DoorHingeSide.Left,a,b,locked:true);
        var right=Leaf(0,DoorHingeSide.Right,b,a,locked:true);
        left.LinkedKeyId=key;right.LinkedKeyId=key;
        manager.AddDoor(left);manager.AddDoor(right);
        Assert.That(manager.UnlockDoor(a,EntityId.New()),Is.False);
        Assert.That(left.IsLocked&&right.IsLocked,Is.True);
        Assert.That(manager.UnlockDoor(b,key),Is.True);
        Assert.That(left.IsLocked||right.IsLocked,Is.False);
        Assert.That(left.LinkedKeyId,Is.Null);
        Assert.That(right.LinkedKeyId,Is.Null);
        Assert.That(left.State,Is.EqualTo(DoorState.Closed));
        Assert.That(right.State,Is.EqualTo(DoorState.Closed));
        Assert.That(manager.UnlockDoor(a,key),Is.False);
    }

    [Test]
    public void DoorPushUsesActualContactAndAdvancesAwayFromPlayer()
    {
        var (body,world)=Fixture();
        var door=Leaf();body.Doors.AddDoor(door);
        var player=SpatialCoordinateMath.Translate(VoxelAddress.FromAbsolute(0,1,0,Size).Center,Size,0,-.1,0);
        var motion=new PhysicalDoorMotion(world,body);
        Assert.That(motion.FindPushContact(player,-Vector2.UnitY,.2f,.25f),Is.SameAs(door));
        Assert.That(motion.TryPush(door,player,.25f,.3f),Is.True);
        Assert.That(door.CurrentAngleDegrees,Is.GreaterThan(0));
        Assert.That(PhysicalDoorPanel.FromDoor(door,Size).Overlaps(player,.25f,Size),Is.False);
    }

    [Test]
    public void TallEnvelopeAboveDoorBlocksRotationWhileSmallRadiusDoesNot()
    {
        var (body,world)=Fixture();
        var door=Leaf();body.Doors.AddDoor(door);
        var panel=PhysicalDoorPanel.FromDoor(door,Size);
        var player=SpatialCoordinateMath.Translate(panel.Hinge,Size,panel.DirectionX*.5,panel.DirectionY*.5,1.3);
        var motion=new PhysicalDoorMotion(world,body);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        Assert.That(motion.CanRotate(door,0,player,.15f),Is.True);
        Assert.That(motion.CanRotate(door,0,player,shape),Is.False);
    }
}
