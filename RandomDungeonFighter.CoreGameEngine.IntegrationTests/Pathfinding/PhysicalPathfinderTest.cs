using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Pathfinding;

public sealed class PhysicalPathfinderTest
{
    [Test]
    public void PathCrossesSegmentAndVerticalStairThenInvalidatesOnClosure()
    {
        var body=new CelestialBodyState();
        var shape=new SphereRegionShape(0,0,0,10);
        body.SetStairs(7,1,1);
        body.SetStairs(8,1,1);
        body.SetStairs(8,1,2);
        body.SetDug(9,1,2);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,shape,body));
        var pathfinder=new PhysicalPathfinder(world,new TerrainMotionSolver(world));
        var start=VoxelAddress.FromAbsolute(7,1,1,8);
        var goal=VoxelAddress.FromAbsolute(9,1,2,8);
        var path=pathfinder.FindPath(start,goal,.25f);
        Assert.That(path,Is.EqualTo(new[]{start,VoxelAddress.FromAbsolute(8,1,1,8),
            VoxelAddress.FromAbsolute(8,1,2,8),goal}));
        Assert.That(pathfinder.FindPath(start,goal,.25f,true),Is.Null);
        body.UndoDug(8,1,2);
        Assert.That(pathfinder.IsValidLink(path![1],path[2],.25f),Is.False);
        Assert.That(pathfinder.FindPath(start,goal,.25f),Is.Null);
    }

    [Test]
    public void OpenAirDoesNotProvideGroundRouteAcrossSegmentBoundary()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,10);
        body.SetRoom(7,1,1);body.SetRoom(8,1,1);body.SetRoom(9,1,1);
        body.SetDug(8,1,0);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var finder=new PhysicalPathfinder(world,new TerrainMotionSolver(world));
        var start=VoxelAddress.FromAbsolute(7,1,1,8);
        var middle=VoxelAddress.FromAbsolute(8,1,1,8);
        var goal=VoxelAddress.FromAbsolute(9,1,1,8);
        Assert.That(finder.FindPath(start,goal,.25f),Is.Null);
        Assert.That(finder.IsValidLink(start,middle,.25f),Is.False);
        body.UndoDug(8,1,0);
        Assert.That(finder.FindPath(start,goal,.25f),Is.EqualTo(new[]{start,middle,goal}));
        Assert.That(finder.TryGetWaypoint(middle,.25f,out var waypoint),Is.True);
        Assert.That(waypoint.Local.Z,Is.EqualTo(1.2501f).Within(.0002));
    }

    [Test]
    public void SupportedLandingCanConnectToExplicitShaftAbove()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,10);
        body.SetRoom(1,1,7);body.SetShaft(1,1,8);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var finder=new PhysicalPathfinder(world,new TerrainMotionSolver(world));
        var landing=VoxelAddress.FromAbsolute(1,1,7,8);
        var shaft=VoxelAddress.FromAbsolute(1,1,8,8);
        Assert.That(finder.FindPath(landing,shaft,.25f),Is.EqualTo(new[]{landing,shaft}));
        Assert.That(finder.FindPath(shaft,landing,.25f),Is.EqualTo(new[]{shaft,landing}));
        Assert.That(finder.FindPath(landing,shaft,.25f,true),Is.Null);
        // Excavate the supporting rock, rather than undoing an excavation.
        body.SetDug(1,1,6);
        Assert.That(finder.IsValidLink(shaft,landing,.25f),Is.False);
        Assert.That(finder.FindPath(shaft,landing,.25f),Is.Null);
    }

    [Test]
    public void OrdinaryVerticalAdjacentRoomsAreNotStairLinks()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,10);
        body.SetRoom(0,0,0);body.SetRoom(0,0,1);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var finder=new PhysicalPathfinder(world,new TerrainMotionSolver(world));
        Assert.That(finder.FindPath(VoxelAddress.FromAbsolute(0,0,0,8),
            VoxelAddress.FromAbsolute(0,0,1,8),.25f),Is.Null);
    }
}
