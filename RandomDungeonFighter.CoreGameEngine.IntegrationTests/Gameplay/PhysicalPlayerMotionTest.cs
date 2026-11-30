using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalPlayerMotionTest
{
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
    public void SupportedLandingAllowsClimbingAndIdleHoldsConnector()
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
        var position=motion.Position;
        motion.ApplyGroundGravity(2);
        Assert.That(motion.Position,Is.EqualTo(position));
        motion.AdjustVertical(-1.4);
        Assert.That(VoxelAddress.FromPosition(motion.Position,8).ToAbsolute(8),
            Is.EqualTo((1L,1L,7L)));
        motion.ApplyGroundGravity(1);
        Assert.That(motion.IsSupported,Is.True);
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
        Assert.That(motion.Position,Is.EqualTo(inside));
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
}
