using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalPlayerMotionTest
{
    [Test]
    public void PlayerClearanceAndNavigationUseTheSameLegacyShapeUntilScaleCutover()
    {
        var body=new CelestialBodyState();body.SetRoom(1,1,7);body.SetRoom(2,1,7);
        var motion=CreateUndergroundMotion(body,7);
        Assert.That(motion.Clearance.Anatomy,Is.Null);
        Assert.That(motion.Clearance.Radius,Is.EqualTo(motion.Radius));
        var start=VoxelAddress.FromAbsolute(1,1,7,8);var end=VoxelAddress.FromAbsolute(2,1,7,8);
        Assert.That(motion.Navigation.FindPath(start,end,motion.Clearance),
            Is.EqualTo(motion.Navigation.FindPath(start,end,motion.Radius)));
        Assert.That(motion.Navigation.TryGetWaypoint(start,motion.Clearance,out var waypoint),Is.True);
        motion.ApplyGroundGravity(1);
        Assert.That(motion.Position.Local.Z,Is.EqualTo(waypoint.Local.Z).Within(.026));
        motion.MoveGround(InputState.None with {StrafeRight=true},0,1);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8),Is.EqualTo(end));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void ClimbingCrossesSegmentBoundaryButCannotContinueThroughUnmarkedRoom()
    {
        var body=new CelestialBodyState();
        body.SetStairs(1,1,7);
        body.SetShaft(1,1,8);
        body.SetRoom(1,1,9);
        body.SetRoom(1,1,10);
        var motion=CreateUndergroundMotion(body,7);

        motion.AdjustVertical(4);

        var cell=VoxelAddress.FromPosition(motion.Position,8);
        Assert.That(cell.ToAbsolute(8),Is.EqualTo((1L,1L,9L)));
        var position=motion.Position;
        motion.AdjustVertical(1);
        Assert.That(motion.Position,Is.EqualTo(position));
    }

    [Test]
    public void SupportedLandingAllowsClimbingButReleasedInputFallsDownOpenShaft()
    {
        var body=new CelestialBodyState();
        body.SetRoom(1,1,7);
        body.SetShaft(1,1,8);
        body.SetStairs(1,1,9);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(1);
        motion.AdjustVertical(1.4);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),
            Is.EqualTo((1L,1L,8L)));
        Assert.That(motion.IsSupported,Is.False);
        for(var i=0;i<120;i++)motion.ApplyGroundGravity(1f/60);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),
            Is.EqualTo((1L,1L,7L)));
        Assert.That(motion.IsSupported,Is.True);
        var settled=motion.Position;
        motion.ApplyGroundGravity(1);
        Assert.That(motion.Position,Is.EqualTo(settled));
    }

    [TestCase(6,10)]
    [TestCase(-3,2)]
    public void UnsupportedShaftFallsAcrossSegmentBoundaryAndStopsAtFirstSolidFloor(int floorCell,int startCell)
    {
        const int size=8;
        var body=new CelestialBodyState();
        body.SetRoom(1,1,floorCell);
        for(var z=floorCell+1;z<=startCell;z++)body.SetShaft(1,1,z);
        var motion=CreateUndergroundMotion(body,startCell);
        var start=motion.Position;
        Assert.That(motion.IsSupported,Is.False);
        for(var i=0;i<240;i++)
        {
            var before=motion.Position;
            motion.ApplyGroundGravity(1f/60);
            var delta=SpatialCoordinateMath.RelativeTo(motion.Position,before,size);
            Assert.That(delta.X,Is.EqualTo(0).Within(.0001));
            Assert.That(delta.Y,Is.EqualTo(0).Within(.0001));
            Assert.That(delta.Z,Is.LessThanOrEqualTo(.0001));
            Assert.That(delta.Z,Is.GreaterThanOrEqualTo(-.101));
        }
        Assert.That(motion.Position.Segment.SegZ,Is.Not.EqualTo(start.Segment.SegZ));
        Assert.That(VoxelAddress.FromPosition(motion.Position,size).ToAbsolute(size),Is.EqualTo((1L,1L,(long)floorCell)));
        Assert.That(motion.Position.Local.Z,
            Is.EqualTo(VoxelAddress.FromAbsolute(1,1,floorCell,size).Z+motion.Radius).Within(.026));
        Assert.That(motion.IsSupported,Is.True);
        var landed=motion.Position;
        motion.ApplyGroundGravity(1);
        Assert.That(motion.Position,Is.EqualTo(landed));
    }

    [Test]
    public void HorizontalShaftSettlesOntoItsFloorInsteadOfFloatingAtCellCenter()
    {
        var body=new CelestialBodyState();
        body.SetShaft(1,1,7);
        body.SetShaft(2,1,7);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(1);
        Assert.That(motion.Position.Local.Z,Is.EqualTo(7+motion.Radius).Within(.026));
        Assert.That(motion.IsSupported,Is.True);
        motion.MoveGround(InputState.None with {StrafeRight=true},0,1);
        motion.ApplyGroundGravity(1);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,1L,7L)));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void BlockedClimbDoesNotResetExistingFallSpeed()
    {
        var body=new CelestialBodyState();
        body.SetRoom(1,1,5);body.SetRoom(1,1,6);body.SetRoom(1,1,7);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(.05f);
        var speed=motion.Capture(0).FallSpeed;
        Assert.That(speed,Is.GreaterThan(0));
        Assert.That(motion.TryAdjustVertical(.2),Is.False);
        Assert.That(motion.Capture(0).FallSpeed,Is.EqualTo(speed));
        motion.ApplyGroundGravity(.05f);
        Assert.That(motion.Capture(0).FallSpeed,Is.GreaterThan(speed));
    }

    [Test]
    public void OrdinaryUnsupportedRoomStillFalls()
    {
        var body=new CelestialBodyState();
        body.SetRoom(1,1,6);body.SetRoom(1,1,7);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(1);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),
            Is.EqualTo((1L,1L,6L)));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void WalkingOffLedgeFallsWithoutVerticalInput()
    {
        var body=new CelestialBodyState();
        body.SetRoom(1,1,7);
        body.SetRoom(2,1,7);body.SetRoom(2,1,6);body.SetRoom(2,1,5);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(1);
        Assert.That(motion.IsSupported,Is.True);
        motion.MoveGround(InputState.None with {StrafeRight=true},0,1);
        Assert.That(motion.IsSupported,Is.False);
        for(var i=0;i<120;i++)motion.ApplyGroundGravity(1f/60);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,1L,5L)));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void RemovingTheSolidFloorDropsTheStationaryActor()
    {
        var body=new CelestialBodyState();
        body.SetRoom(1,1,7);body.SetRoom(1,1,5);
        var motion=CreateUndergroundMotion(body,7);
        motion.ApplyGroundGravity(1);
        Assert.That(motion.IsSupported,Is.True);
        // Equivalent authoritative voxel change to excavating the block.
        body.SetRoom(1,1,6);
        Assert.That(motion.IsSupported,Is.False);
        for(var i=0;i<120;i++)motion.ApplyGroundGravity(1f/60);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((1L,1L,5L)));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void PassiveSurfaceGravityEntersStraightShaftAndSettlesUnderground()
    {
        const int size=8;
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        body.SetShaft(0,0,15);body.SetShaft(0,0,14);body.SetShaft(0,0,13);body.SetRoom(0,0,12);
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>body));
        var start=VoxelAddress.FromAbsolute(0,0,16,size).Center;
        var player=new PlaceholderEntity(EntityId.New(),start);
        var restored=new PhysicalMovementSnapshot(start,PhysicalMovementContext.Surface,region.Id,0,0,0,0,0);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),restored,getBodyState:id=>body);
        for(var i=0;i<240;i++)motion.ApplyGroundGravity(1f/60);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
        Assert.That(motion.BodyId,Is.EqualTo(region.Id));
        Assert.That(VoxelAddress.FromPosition(motion.Position,size).ToAbsolute(size),Is.EqualTo((0L,0L,12L)));
        Assert.That(motion.IsSupported,Is.True);
        Assert.That(motion.Position,Is.EqualTo(player.Position));
    }

    [Test]
    public void ClimbingStopsAtSolidCapWithoutChangingWorldContext()
    {
        var body=new CelestialBodyState();
        body.SetStairs(1,1,7);
        body.SetShaft(1,1,8);
        var motion=CreateUndergroundMotion(body,7);

        motion.AdjustVertical(4);

        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),
            Is.EqualTo((1L,1L,8L)));
        Assert.That(motion.Position.Local.Z,Is.LessThanOrEqualTo(.651f));
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
    }

    [Test]
    public void ShaftTurnsAcrossVerticalAndHorizontalFacesWithoutTeleport()
    {
        var body=new CelestialBodyState();
        body.SetShaft(1,1,7);body.SetShaft(2,1,7);
        body.SetShaft(2,1,8);body.SetShaft(2,2,8);
        var motion=CreateUndergroundMotion(body,7);
        motion.MoveGround(InputState.None with {StrafeRight=true},0,.55f);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,1L,7L)));
        for(var i=0;i<20;i++)motion.AdjustVertical(.15);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,1L,8L)));
        for(var i=0;i<20;i++)motion.MoveGround(InputState.None with {Down=true},0,.15f);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,2L,8L)));
        for(var i=0;i<20;i++)motion.MoveGround(InputState.None with {Up=true},0,.15f);
        for(var i=0;i<20;i++)motion.AdjustVertical(-.15);
        for(var i=0;i<20;i++)motion.MoveGround(InputState.None with {StrafeLeft=true},0,.15f);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((1L,1L,7L)));
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
    }

    [Test]
    public void ShaftTurnCannotCreateAnOpeningThroughSolidRock()
    {
        var body=new CelestialBodyState();
        body.SetShaft(1,1,7);body.SetShaft(2,1,7);
        var motion=CreateUndergroundMotion(body,7);
        motion.MoveGround(InputState.None with {StrafeRight=true},0,.55f);
        for(var i=0;i<20;i++)motion.AdjustVertical(.15);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((2L,1L,7L)));
        Assert.That(body.IsDug(2,1,8),Is.False);
    }

    [Test]
    public void KnockbackSweepsAgainstWallAndDoesNotMoveForCoincidentSource()
    {
        var body=new CelestialBodyState();body.SetRoom(1,1,7);body.SetRoom(2,1,7);
        var motion=CreateUndergroundMotion(body,7);
        var start=motion.Position;
        Assert.That(motion.ApplyKnockback(start,1),Is.False);
        var source=SpatialCoordinateMath.Translate(start,8,-1,0,0);
        Assert.That(motion.ApplyKnockback(source,4),Is.True);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8).X,Is.EqualTo(2));
        Assert.That(motion.Position.Local.X,Is.LessThanOrEqualTo(2.651f));
    }

    private static PhysicalPlayerMotion CreateUndergroundMotion(CelestialBodyState body,int z)
    {
        const int size=8;
        var shape=new SphereRegionShape(0,0,0,10);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        var start=VoxelAddress.FromAbsolute(1,1,z,size).Center;
        var player=new PlaceholderEntity(EntityId.New(),start);
        return new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Underground,0,(0,0,0)),
            getBodyState:id=>id==region.Id?body:null);
    }

    [Test]
    public void EnterAndExitCarvedMouthThroughActualAdjacentVoxels()
    {
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=8};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(8));
        var body=new CelestialBodyState();
        body.SetShaft(15,0,0);body.SetShaft(14,0,0);body.SetRoom(13,0,0);
        var queries=new WorldVolumeQueries(8,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        var start=new SpatialCoordinate(2,0,0,.5f,.5f,.5f);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),getBodyState:id=>body);
        motion.AdjustVertical(-4);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),Is.EqualTo((15L,0L,0L)));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
        var inside=motion.Position;
        motion.ApplyGroundGravity(1);
        var settling=SpatialCoordinateMath.RelativeTo(motion.Position,inside,8);
        Assert.That(settling.X,Is.EqualTo(0).Within(.0001));
        Assert.That(settling.Y,Is.EqualTo(0).Within(.0001));
        Assert.That(settling.Z,Is.LessThanOrEqualTo(0));
        Assert.That(motion.IsSupported,Is.True);
        motion.MoveGround(InputState.None with { StrafeRight=true },0,2);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
        Assert.That(motion.BodyId,Is.EqualTo(region.Id));
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8).X,Is.EqualTo(16));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
    }

    [Test]
    public void TravelAndDescentUseActualDiagonalSurfaceMouth()
    {
        const int size=8;
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        // (12,10,0) is exterior; (11,10,0) is inside the sphere.
        body.SetShaft(11,10,0);body.SetRoom(10,10,0);
        body.SetDungeonEntrance(0,10,10,0);
        body.AddSurfaceEntryPosition(Math.PI/2,Math.Atan2(10.5,12.5),12,10,0,0);
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>body));
        var start=new SpatialCoordinate(2,0,0,.5f,.5f,.5f);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),getBodyState:id=>body);
        Assert.That(motion.TryTravelToSurfaceEntry(new(region.Id,0)),Is.True);
        Assert.That(motion.Position,Is.EqualTo(VoxelAddress.FromAbsolute(12,10,0,size).Center));
        motion.AdjustVertical(-2);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
        Assert.That(VoxelAddress.FromPosition(motion.Position,size).ToAbsolute(size),Is.EqualTo((11L,10L,0L)));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
        motion.MoveGround(InputState.None with {StrafeRight=true},0,2);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
    }

    [TestCase(1)]
    [TestCase(3)]
    public void GeneratedEntranceCanBeEnteredTraversedAndExitedWithBoundedPlayerMotion(int levels)
    {
        const int size=16;
        var sphere=new SphereRegionShape(0,0,0,3);
        var config=new SessionConfig(size,42,6,RoomCount:3,MinRoomCount:1,
            MinDungeonLevels:levels,MaxDungeonLevels:levels,StairChancePercent:100,
            MinDoorsPerCorridor:0,MaxDoorsPerCorridor:0,MinDoorsPerRoom:0,MaxDoorsPerRoom:0)
            {UseConnectedPhysicalStairs=true};
        var generated=SphereDungeonGenerator.Generate(sphere,config,size,42);
        var body=generated.DigState;
        var entry=generated.Layout.SurfaceEntries.Single();
        var exterior=VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size);
        var entrance=body.GetDungeonEntrance(entry.DungeonIndex);
        Assert.That(entrance,Is.Not.Null);
        var (x,y,z)=entrance!.Value;
        var goal=VoxelAddress.FromAbsolute(x,y,z,size);
        var region=new Region(Guid.NewGuid(),"Generated",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        var start=VoxelAddress.FromAbsolute(49,0,0,size).Center;
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),getBodyState:id=>body);
        Assert.That(motion.TryTravelToSurfaceEntry(new(region.Id,entry.DungeonIndex)),Is.True);
        Assert.That(motion.Position,Is.EqualTo(exterior.Center));
        var clearance=new TerrainMotionSolver(queries);
        for(var i=0;i<20&&motion.Context==PhysicalMovementContext.Surface;i++)
        {
            var before=motion.Position;
            motion.AdjustVertical(-.1);
            AssertBoundedMotion(motion,clearance,before,size,.1f);
        }
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
        var mouth=VoxelAddress.FromPosition(motion.Position,size);
        var route=FindGeneratedConnectorRoute(queries,mouth,goal);
        Assert.That(route.Count,Is.GreaterThan(1));
        foreach(var cell in route)WalkToGeneratedConnector(motion,clearance,cell.Center,size);
        Assert.That(VoxelAddress.FromPosition(motion.Position,size),Is.EqualTo(goal));
        Assert.That(generated.Layout.Levels.Count,Is.EqualTo(levels));
        var traversed=new List<VoxelAddress>{goal};
        foreach(var level in generated.Layout.Levels.OrderBy(l=>l.Index).Skip(1))
        {
            var landing=generated.Layout.Junctions.Single(j=>j.LevelIndex==level.Index&&j.DungeonIndex==level.DungeonIndex&&
                j.Type==RandomDungeonFighter.CoreGameEngine.DungeonGen.Models.JunctionType.CorridorToStairsBottom);
            var destination=VoxelAddress.FromAbsolute(landing.CenterAbsX,landing.CenterAbsY,level.AbsZ,size);
            var path=motion.Navigation.FindPath(traversed[^1],destination,motion.Radius);
            Assert.That(path,Is.Not.Null,$"No supported route to level {level.Index}");
            foreach(var cell in path!.Skip(1))
            {
                Assert.That(motion.Navigation.TryGetWaypoint(cell,motion.Radius,out var waypoint),Is.True);
                WalkToGeneratedConnector(motion,clearance,waypoint,size);
                traversed.Add(cell);
            }
            Assert.That(VoxelAddress.FromPosition(motion.Position,size),Is.EqualTo(destination));
        }
        foreach(var cell in traversed.AsEnumerable().Reverse().Skip(1))
        {
            Assert.That(motion.Navigation.TryGetWaypoint(cell,motion.Radius,out var waypoint),Is.True);
            WalkToGeneratedConnector(motion,clearance,waypoint,size);
        }
        foreach(var cell in route.Reverse().Skip(1))WalkToGeneratedConnector(motion,clearance,cell.Center,size);
        WalkToGeneratedConnector(motion,clearance,exterior.Center,size,leaving:true);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
        Assert.That(motion.BodyId,Is.EqualTo(region.Id));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
    }

    private static IReadOnlyList<VoxelAddress> FindGeneratedConnectorRoute(WorldVolumeQueries world,
        VoxelAddress start,VoxelAddress goal)
    {
        var faces=new[]{(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)};
        var previous=new Dictionary<VoxelAddress,VoxelAddress>{{start,start}};
        var pending=new Queue<VoxelAddress>();
        pending.Enqueue(start);
        while(pending.TryDequeue(out var cell))
        {
            if(cell==goal)
            {
                var path=new List<VoxelAddress>{goal};
                while(path[^1]!=start)path.Add(previous[path[^1]]);
                path.Reverse();
                return path;
            }
            foreach(var (dx,dy,dz) in faces)
            {
                var next=cell.Offset(dx,dy,dz,world.SegmentSize);
                if(world.GetKind(next)!=SegmentTileKind.Open||!world.IsVerticalConnector(next)||
                   !previous.TryAdd(next,cell))continue;
                pending.Enqueue(next);
            }
        }
        Assert.Fail("No face-connected generated entrance route.");
        return Array.Empty<VoxelAddress>();
    }

    private static void WalkToGeneratedConnector(PhysicalPlayerMotion motion,TerrainMotionSolver clearance,
        SpatialCoordinate target,int size,bool leaving=false)
    {
        var goal=VoxelAddress.FromPosition(target,size);
        for(var i=0;i<60;i++)
        {
            if(leaving&&motion.Context==PhysicalMovementContext.Surface)
            {
                Assert.That(VoxelAddress.FromPosition(motion.Position,size),Is.EqualTo(goal));
                return;
            }
            var d=PhysicalSight.Difference(target,motion.Position,size);
            if(d.Length()<.02f&&!leaving)return;
            var before=motion.Position;
            var ax=Math.Abs(d.X);var ay=Math.Abs(d.Y);var az=Math.Abs(d.Z);
            var step=Math.Min(.12f,Math.Max(ax,Math.Max(ay,az)));
            var climbed=false;
            if(az>=ax&&az>=ay)climbed=motion.TryAdjustVertical(Math.CopySign(step,d.Z));
            else if(ax>=ay)
                motion.MoveGround(InputState.None with{StrafeRight=d.X>0,StrafeLeft=d.X<0},0,step);
            else motion.MoveGround(InputState.None with{Down=d.Y>0,Up=d.Y<0},0,step);
            AssertBoundedMotion(motion,clearance,before,size,step);
            if(!leaving)
            {
                Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
                // Deliberate vertical input uses the same exclusive climb/fall
                // sequencing as UpdatePhysical. Horizontal movement still falls.
                if(!climbed||!motion.CanContinueVerticalMotion)motion.ApplyGroundGravity(.05f);
            }
        }
        Assert.Fail($"Generated connector movement did not reach {goal}; requested {target}; actual {motion.Position}; supported {motion.IsSupported}; fall speed {motion.Capture(0).FallSpeed}.");
    }

    private static void AssertBoundedMotion(PhysicalPlayerMotion motion,TerrainMotionSolver clearance,
        SpatialCoordinate before,int size,float budget)
    {
        Assert.That(PhysicalSight.Difference(motion.Position,before,size).Length(),
            Is.LessThanOrEqualTo(budget+.001f));
        Assert.That(clearance.CanOccupy(motion.Position,motion.Radius),Is.True);
    }

    [Test]
    public void SurfaceDescentCannotEnterUncarvedRock()
    {
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=8};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(8));
        var body=new CelestialBodyState();
        var queries=new WorldVolumeQueries(8,a=>spatial.CreateVolume(a,id=>body));
        var start=new SpatialCoordinate(2,0,0,.5f,.5f,.5f);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)));
        motion.AdjustVertical(-4);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8).X,Is.EqualTo(16));
        Assert.That(new TerrainMotionSolver(queries).CanOccupy(motion.Position,.35f),Is.True);
    }

    [Test]
    public void SurfaceMotionAndLaunchKeepSameCanonicalEntityAndSnapshot()
    {
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=8};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(8));
        var body=new CelestialBodyState();
        var queries=new WorldVolumeQueries(8,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        var start=new SpatialCoordinate(2,0,0,0,0,0);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)));
        Assert.That(motion.View(0).BodyId, Is.EqualTo(region.Id));
        motion.MoveGround(new InputState(true,false,false,false),0,1);
        Assert.That(motion.Position,Is.EqualTo(player.Position));
        Assert.That(motion.Position,Is.Not.EqualTo(start));
        motion.AdjustVertical(12);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Space));
        Assert.That(motion.BodyId,Is.Null);
        Assert.That(motion.View(0).BodyId, Is.Null);
        var snapshot=motion.Capture(.2f);
        var restored=new PhysicalPlayerMotion(player,spatial,queries,motion.View(.2f),snapshot);
        Assert.That(restored.Capture(.2f),Is.EqualTo(snapshot));
        restored.StepFlight(InputState.None,.1,6);
        Assert.That(restored.Position,Is.EqualTo(player.Position));
        Assert.That(restored.Position,Is.Not.EqualTo(snapshot.Position));
    }

    [Test]
    public void ExplicitSurfaceTravelPreservesBodyAndEntityAndNeverEntersUnderground()
    {
        var (motion,body,region,player)=SurfaceTravelFixture();
        var start=motion.Position;
        Assert.That(motion.TryTravelToSurfaceEntry(new(region.Id,0)),Is.True);
        Assert.That(motion.Position,Is.Not.EqualTo(start));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
        Assert.That(motion.BodyId,Is.EqualTo(region.Id));
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8).X,Is.LessThan(0));
    }

    [Test]
    public void SurfaceTravelRejectsWrongBodyMissingEntranceAndSpace()
    {
        var (motion,body,region,player)=SurfaceTravelFixture();
        var start=motion.Position;
        Assert.That(motion.TryTravelToSurfaceEntry(new(Guid.NewGuid(),0)),Is.False);
        Assert.That(motion.TryTravelToSurfaceEntry(new(region.Id,99)),Is.False);
        Assert.That(motion.Position,Is.EqualTo(start));
        motion.AdjustVertical(12);
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Space));
        var inSpace=motion.Position;
        Assert.That(motion.TryTravelToSurfaceEntry(new(region.Id,0)),Is.False);
        Assert.That(motion.Position,Is.EqualTo(inSpace));
    }

    private static (PhysicalPlayerMotion Motion,CelestialBodyState Body,Region Region,PlaceholderEntity Player)
        SurfaceTravelFixture()
    {
        const int size=8;
        var shape=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        body.SetRoom(-13,0,0);
        body.SetDungeonEntrance(0,-13,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,Math.PI,-16,0,0,0);
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        var start=new SpatialCoordinate(2,0,0,.5f,.5f,.5f);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),
            getBodyState:id=>id==region.Id?body:null);
        return (motion,body,region,player);
    }

    [Test]
    public void CandidateAnatomicalPlayerFallsAndClimbsAcrossPolarMouthWithCorrectUp()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        body.SetShaft(0,0,15);body.SetShaft(0,0,14);body.SetRoom(0,0,13);
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>body));
        var start=VoxelAddress.FromAbsolute(0,0,16,size).Center;
        var player=new PlaceholderEntity(EntityId.New(),start);
        var envelope=new AnatomicalCollisionEnvelope(.15f,.45f);
        var restored=new PhysicalMovementSnapshot(start,PhysicalMovementContext.Surface,region.Id,0,0,0,0,0);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),restored,
            getBodyState:id=>body,anatomy:envelope);
        var terrain=new TerrainMotionSolver(queries);
        Assert.That(motion.Clearance.Up.Z,Is.GreaterThan(.99f));
        for(var i=0;i<180;i++)
        {
            motion.ApplyGroundGravity(1f/60);
            Assert.That(motion.Clearance.CanOccupy(terrain,motion.Position),Is.True);
        }
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
        Assert.That(motion.Clearance.Up,Is.EqualTo(Vector3.UnitZ));
        Assert.That(VoxelAddress.FromPosition(motion.Position,size).ToAbsolute(size),Is.EqualTo((0L,0L,13L)));
        Assert.That(motion.Position.Local.Z,Is.EqualTo(5.45f).Within(.026));
        Assert.That(motion.IsSupported,Is.True);
        for(var i=0;i<50&&motion.Context==PhysicalMovementContext.Underground;i++)
        {
            motion.AdjustVertical(.1);
            Assert.That(motion.Clearance.CanOccupy(terrain,motion.Position),Is.True);
        }
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Surface));
        Assert.That(motion.Clearance.Up.Z,Is.GreaterThan(.99f));
        Assert.That(motion.Position,Is.EqualTo(player.Position));
    }

    [Test]
    public void CandidateSurfaceWalkingUpdatesRadialOrientationAtAcceptedPosition()
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,2);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        var queries=new WorldVolumeQueries(size,a=>spatial.CreateVolume(a,id=>body));
        var start=new SpatialCoordinate(2,0,0,2,.5f,.5f);
        var player=new PlaceholderEntity(EntityId.New(),start);
        var envelope=new AnatomicalCollisionEnvelope(.15f,.45f);
        var restored=new PhysicalMovementSnapshot(start,PhysicalMovementContext.Surface,region.Id,0,0,0,0,0);
        var motion=new PhysicalPlayerMotion(player,spatial,queries,
            new PhysicalPlayerView(start,PhysicalMovementContext.Surface,0,(0,0,0)),restored,
            getBodyState:id=>body,anatomy:envelope);
        var before=motion.Clearance.Up;
        motion.MoveGround(InputState.None with{StrafeRight=true},0,1);
        Assert.That(motion.Position,Is.Not.EqualTo(start));
        Assert.That(motion.Clearance.Up,Is.Not.EqualTo(before));
        var radial=Vector3.Normalize(PhysicalSight.Difference(motion.Position,
            new SpatialCoordinate(0,0,0,0,0,0),size));
        Assert.That(Vector3.Distance(radial,motion.Clearance.Up),Is.LessThan(.00001f));
        Assert.That(motion.Clearance.CanOccupy(new TerrainMotionSolver(queries),motion.Position),Is.True);
    }
}
