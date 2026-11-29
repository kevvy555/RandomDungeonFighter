using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Pathfinding;

public sealed class PhysicalPathfinderDoorTest
{
    [Test]
    public void LivePanelBlocksExistingLinkUntilDoorDestroyed()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,10);
        body.SetDug(1,1,1);
        body.SetDug(1,2,1);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var solver=new TerrainMotionSolver(world,(p,r)=>PhysicalDoorCollision.IsBlocked(body.Doors,p,r,8));
        var pathfinder=new PhysicalPathfinder(world,solver);
        var start=VoxelAddress.FromAbsolute(1,1,1,8);
        var end=VoxelAddress.FromAbsolute(1,2,1,8);
        Assert.That(pathfinder.FindPath(start,end,.25f),Is.Not.Null);
        var door=new DoorInstance(EntityId.New())
        {
            Position=new SpatialCoordinate(1,1,1,0,0,0),Width=1,
            FaceDirection=CardinalDirection.North,SwingDirection=DoorSwingDirection.Left
        };
        body.Doors.AddDoor(door);
        Assert.That(pathfinder.IsValidLink(start,end,.25f),Is.False);
        Assert.That(pathfinder.FindPath(start,end,.25f),Is.Null);
        door.State=DoorState.Destroyed;
        Assert.That(pathfinder.IsValidLink(start,end,.25f),Is.True);
    }
}
