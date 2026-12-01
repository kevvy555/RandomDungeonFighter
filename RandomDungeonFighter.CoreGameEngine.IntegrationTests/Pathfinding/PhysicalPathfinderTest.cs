using System.Numerics;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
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

    [TestCase(1)]
    [TestCase(3)]
    public void GeneratedEntranceAndStairRoutesAcceptAllSeededSpeciesAtCandidateScale(int levels)
    {
        const int size=16;
        var sphere=new SphereRegionShape(0,0,0,3);
        var config=new SessionConfig(size,42,6,RoomCount:3,MinRoomCount:1,
            MinDungeonLevels:levels,MaxDungeonLevels:levels,StairChancePercent:100,
            MinDoorsPerCorridor:0,MaxDoorsPerCorridor:0,MinDoorsPerRoom:0,MaxDoorsPerRoom:0)
            {UseConnectedPhysicalStairs=true};
        var generated=SphereDungeonGenerator.Generate(sphere,config,size,42);
        var body=generated.DigState;
        var world=new WorldVolumeQueries(size,a=>new CelestialSegmentVolume(a,size,sphere,body));
        var solver=new TerrainMotionSolver(world);
        var finder=new PhysicalPathfinder(world,solver);
        var entry=generated.Layout.SurfaceEntries.Single();
        var exterior=VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size);
        var radial=Vector3.Normalize(PhysicalSight.Difference(exterior.Center,
            new SpatialCoordinate(0,0,0,0,0,0),size));
        var mouth=new PhysicalSurfaceEntranceMotion(world,solver).FindMouth(exterior,radial);
        Assert.That(mouth,Is.Not.Null);
        var entrance=body.GetDungeonEntrance(entry.DungeonIndex);
        Assert.That(entrance,Is.Not.Null);
        var (x,y,z)=entrance!.Value;
        var goal=VoxelAddress.FromAbsolute(x,y,z,size);
        var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
        var calibration=new PhysicalAnatomyCalibration(AnatomicalCollisionEnvelope.CandidateMetresPerTile);
        foreach(var species in store.AllSpecies)
        {
            var layout=CreatureRigLayout.Build(new SpeciesBodyGenerator().Generate(species,42));
            var shape=calibration.Shape(layout,Vector3.UnitZ);
            var envelope=shape.Anatomy!.Value;
            Assert.That(solver.TrySweepReoriented(exterior.Center,mouth!.Value.Center,envelope,radial,Vector3.UnitZ,out var reached),
                Is.True,$"{species.SpeciesId}: cannot enter generated mouth");
            Assert.That(reached,Is.EqualTo(mouth.Value.Center));
            Assert.That(solver.TrySweepReoriented(mouth.Value.Center,exterior.Center,envelope,Vector3.UnitZ,radial,out _),
                Is.True,$"{species.SpeciesId}: cannot exit generated mouth");
            AssertRoute(finder,mouth.Value,goal,shape,species.SpeciesId);
            var previous=goal;
            foreach(var level in generated.Layout.Levels.OrderBy(l=>l.Index).Skip(1))
            {
                var landing=generated.Layout.Junctions.Single(j=>j.LevelIndex==level.Index&&j.DungeonIndex==level.DungeonIndex&&
                    j.Type==RandomDungeonFighter.CoreGameEngine.DungeonGen.Models.JunctionType.CorridorToStairsBottom);
                var destination=VoxelAddress.FromAbsolute(landing.CenterAbsX,landing.CenterAbsY,level.AbsZ,size);
                AssertRoute(finder,previous,destination,shape,species.SpeciesId);
                previous=destination;
            }
        }
    }

    private static void AssertRoute(PhysicalPathfinder finder,VoxelAddress from,VoxelAddress to,
        PhysicalClearanceShape shape,string species)
    {
        var forward=finder.FindPath(from,to,shape);
        var reverse=finder.FindPath(to,from,shape);
        Assert.That(forward,Is.Not.Null,$"{species}: no route from {from} to {to}");
        Assert.That(reverse,Is.Not.Null,$"{species}: no return route from {to} to {from}");
        foreach(var path in new[]{forward!,reverse!})
        for(var i=1;i<path.Length;i++)
            Assert.That(finder.IsValidLink(path[i-1],path[i],shape),Is.True,species);
    }
}
