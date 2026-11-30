using NUnit.Framework;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

public sealed class PhysicalEntranceConnectorTest
{
    [Test]
    public void LineCrossesAllAxesWithOnlyFaceAdjacentSteps()
    {
        var start=VoxelAddress.FromAbsolute(-9,3,7,8);
        var end=VoxelAddress.FromAbsolute(1,-1,10,8);
        var path=PhysicalEntranceConnector.FaceConnectedLine(start,end,8);
        Assert.That(path.Count,Is.EqualTo(18));
        Assert.That(path[0],Is.EqualTo(start));
        Assert.That(path[^1],Is.EqualTo(end));
        for(var i=1;i<path.Count;i++)
        {
            var d=SpatialCoordinateMath.RelativeTo(path[i].Center,path[i-1].Center,8);
            Assert.That(Math.Abs(d.X)+Math.Abs(d.Y)+Math.Abs(d.Z),Is.EqualTo(1));
        }
    }

    [Test]
    public void GeneratedEntranceConnectsToOutsideWithoutChangingExistingEntrance()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetDug(10,0,0);
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,16,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.True);
        for(var x=11;x<16;x++)Assert.That(body.IsShaft(x,0,0),Is.True);
        Assert.That(body.GetDungeonEntrance(0),Is.EqualTo((10L,0L,0L)));
        Assert.That(body.IsShaft(10,0,0),Is.False);
    }

    [Test]
    public void PrecarvedSurfaceMarkerBecomesClimbableButRoomIdentityIsRetained()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetRoom(10,0,0);
        body.SetRoom(11,0,0);
        body.SetDug(14,0,0);
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,14,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.True);
        Assert.That(body.IsRoom(11,0,0),Is.True);
        Assert.That(body.IsShaft(11,0,0),Is.False);
        Assert.That(body.IsShaft(14,0,0),Is.True);
        Assert.That(body.IsShaft(15,0,0),Is.True);
    }

    [Test]
    public void EntrancePreflightRejectsUnallocatedIntermediateSegmentWithoutCarving()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,3);
        var body=new CelestialBodyState();
        body.SetDug(5,0,0);
        body.SetDungeonEntrance(0,5,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,24,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        allocation.AllocatedSegments.Remove(new SegmentAddress(1,0,0));
        Assert.That(PhysicalEntranceConnector.TryPlan(sphere,size,allocation,
            VoxelAddress.FromAbsolute(5,0,0,size),VoxelAddress.FromAbsolute(24,0,0,size),
            Math.PI/2,0,out var route),Is.False);
        Assert.That(route,Is.Empty);
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,size,body,allocation,0),Is.False);
        Assert.That(body.DugCount,Is.EqualTo(1));
    }

    [Test]
    public void PlannedMouthHasAnActualFaceAdjacentExteriorCell()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,2);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(size,42,6),size,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryPlan(sphere,size,allocation,
            VoxelAddress.FromAbsolute(7,5,3,size),VoxelAddress.FromAbsolute(12,10,4,size),
            Math.Acos(.25),Math.Atan2(10,12),out var path,out var exterior),Is.True);
        Assert.That(sphere.ContainsVoxel(exterior.Segment,size,exterior.X,exterior.Y,exterior.Z),Is.False);
        var delta=SpatialCoordinateMath.RelativeTo(exterior.Center,path[^1].Center,size);
        Assert.That(Math.Abs(delta.X)+Math.Abs(delta.Y)+Math.Abs(delta.Z),Is.EqualTo(1));
    }

    [Test]
    public void SparsePhysicalGenerationDoesNotPublishUnallocatedGeometryOrPhantomEntrance()
    {
        const int size=16;
        var sphere=new SphereRegionShape(0,0,0,3);
        var config=new SessionConfig(size,42,6,RoomCount:3,MinRoomCount:1,
            MinDungeonLevels:1,MaxDungeonLevels:1,AllSegments:false,RandomSegments:true,
            MinSegments:1,MaxSegments:1){UseConnectedPhysicalStairs=true};
        var result=SphereDungeonGenerator.Generate(sphere,config,size,42);
        foreach(var (x,y,z) in result.DigState.DugPositions)
            Assert.That(result.Layout.AllocatedSegments,Does.Contain(VoxelAddress.FromAbsolute(x,y,z,size).Segment));
        Assert.That(result.Layout.SurfaceEntries.Count,Is.EqualTo(result.Layout.Dungeons.Count));
        foreach(var dungeon in result.Layout.Dungeons)
            Assert.That(result.DigState.GetDungeonEntrance(dungeon.Index),Is.Not.Null);
        var repeat=SphereDungeonGenerator.Generate(sphere,config,size,42);
        Assert.That(repeat.Layout.SurfaceEntries,Is.EqualTo(result.Layout.SurfaceEntries));
        Assert.That(repeat.DigState.DugPositions,Is.EquivalentTo(result.DigState.DugPositions));
    }

    [TestCase(1)]
    [TestCase(3)]
    public void PhysicalGenerationPublishesReachableExteriorForSuccessfulDungeon(int levels)
    {
        const int size=16;
        var sphere=new SphereRegionShape(0,0,0,3);
        var config=new SessionConfig(size,42,6,RoomCount:3,MinRoomCount:1,
            MinDungeonLevels:levels,MaxDungeonLevels:levels,StairChancePercent:100){UseConnectedPhysicalStairs=true};
        var result=SphereDungeonGenerator.Generate(sphere,config,size,42);
        Assert.That(result.Layout.Dungeons.Count,Is.EqualTo(1));
        var entry=result.Layout.SurfaceEntries.Single();
        var exterior=VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size);
        Assert.That(sphere.ContainsVoxel(exterior.Segment,size,exterior.X,exterior.Y,exterior.Z),Is.False);
        var directions=new[]{(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)};
        var reached=new HashSet<VoxelAddress>{exterior};
        var pending=new Queue<VoxelAddress>();
        pending.Enqueue(exterior);
        while(pending.TryDequeue(out var current))
        {
            foreach(var (dx,dy,dz) in directions)
            {
                var cell=current.Offset(dx,dy,dz,size);
                if(!sphere.ContainsVoxel(cell.Segment,size,cell.X,cell.Y,cell.Z))continue;
                var (x,y,z)=cell.ToAbsolute(size);
                if(result.DigState.IsDug(x,y,z)&&reached.Add(cell))pending.Enqueue(cell);
            }
        }
        var entrance=result.DigState.GetDungeonEntrance(entry.DungeonIndex);
        Assert.That(entrance,Is.Not.Null);
        var (ex,ey,ez)=entrance!.Value;
        Assert.That(reached,Does.Contain(VoxelAddress.FromAbsolute(ex,ey,ez,size)));
        Assert.That(result.Layout.Levels.Count,Is.EqualTo(levels),
            "The generous all-segment fixture should generate all requested levels.");
        var orderedLevels=result.Layout.Levels.OrderBy(l=>l.AbsZ).ToArray();
        for(var i=1;i<orderedLevels.Length;i++)
            Assert.That(orderedLevels[i].AbsZ-orderedLevels[i-1].AbsZ,Is.GreaterThanOrEqualTo(SessionConfig.MinimumPhysicalLevelSpacing));
        foreach(var landing in result.Layout.Junctions.Where(j=>j.Type==
            RandomDungeonFighter.CoreGameEngine.DungeonGen.Models.JunctionType.CorridorToStairsBottom))
        {
            var level=result.Layout.Levels.Single(l=>l.DungeonIndex==landing.DungeonIndex&&l.Index==landing.LevelIndex);
            Assert.That(reached,Does.Contain(VoxelAddress.FromAbsolute(landing.CenterAbsX,landing.CenterAbsY,level.AbsZ,size)));
        }
        foreach(var room in result.Layout.Rooms)
        {
            var level=result.Layout.Levels.Single(l=>l.DungeonIndex==room.DungeonIndex&&l.Index==room.LevelIndex);
            Assert.That(reached,Does.Contain(VoxelAddress.FromAbsolute(room.CenterAbsX,room.CenterAbsY,level.AbsZ,size)));
        }
    }

    [Test]
    public void AcceptedEntranceReservesShaftAndOverlyingFloorButNotExistingJunctionPad()
    {
        const int size=8;
        var body=new CelestialBodyState();
        body.SetJunction(0,0,0,6);
        var isolation=new PhysicalDungeonIsolation(body);
        // In generation the isolation snapshot predates the new junction.
        var fresh=new CelestialBodyState();
        var current=new PhysicalDungeonIsolation(fresh);
        fresh.SetJunction(0,0,0,6);
        var route=new[]{VoxelAddress.FromAbsolute(0,0,0,size),
            VoxelAddress.FromAbsolute(-1,0,0,size),VoxelAddress.FromAbsolute(-2,0,0,size)};
        current.ReserveEntrance(route,size,fresh);
        Assert.That(current.IsReserved(0,0,0),Is.False);
        Assert.That(current.IsReserved(-1,0,0),Is.True);
        Assert.That(current.IsReserved(-1,0,1),Is.True);
        Assert.That(current.IsReserved(1,0,0),Is.False);
        Assert.That(current.IsReserved(-1,1,0),Is.False);
        Assert.That(fresh.DugCount,Is.EqualTo(1));
        Assert.That(isolation.IsReserved(1,0,0),Is.True);
    }

    [Test]
    public void MissingCarvedEntranceDoesNotCreateAnUnconnectedTunnel()
    {
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();
        body.SetDungeonEntrance(0,10,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,14,0,0,0);
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(8,42,6),8,new Random(42));
        Assert.That(PhysicalEntranceConnector.TryConnect(sphere,8,body,allocation,0),Is.False);
        Assert.That(body.DugCount,Is.Zero);
    }
}
