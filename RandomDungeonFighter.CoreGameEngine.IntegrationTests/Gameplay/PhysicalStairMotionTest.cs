using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalStairMotionTest
{
    private const int Size = 8;
    private const float Radius = .35f;

    [Test]
    public void WalkingFollowsGeneratedTreadsInBothDirectionsAcrossSegmentBoundary()
    {
        var (body,spatial,world,region) = Fixture();
        var start = VoxelAddress.FromAbsolute(6,0,3,Size).Center;
        var player = new PlaceholderEntity(EntityId.New(),start);
        var motion = new PhysicalPlayerMotion(player,spatial,world,
            new PhysicalPlayerView(start,PhysicalMovementContext.Underground,0,(0,0,0)),
            getBodyState:id=>id==region.Id?body:null);
        var clearance = new TerrainMotionSolver(world);
        Walk(motion,clearance,InputState.None with { StrafeRight=true },(9L,0L,0L));
        Assert.That(motion.Position.Segment.SegX,Is.EqualTo(1));
        Walk(motion,clearance,InputState.None with { StrafeLeft=true },(6L,0L,3L));
        Assert.That(motion.Position.Segment.SegX,Is.Zero);
        Assert.That(motion.Position,Is.EqualTo(player.Position));
        Assert.That(motion.Context,Is.EqualTo(PhysicalMovementContext.Underground));
    }

    [Test]
    public void IdleActorOnOpenStairBridgeFallsToActualTread()
    {
        var (body,spatial,world,region)=Fixture();
        var start=VoxelAddress.FromAbsolute(7,0,3,Size).Center;
        var player=new PlaceholderEntity(EntityId.New(),start);
        var motion=new PhysicalPlayerMotion(player,spatial,world,
            new PhysicalPlayerView(start,PhysicalMovementContext.Underground,0,(0,0,0)),
            getBodyState:id=>id==region.Id?body:null);
        Assert.That(motion.IsSupported,Is.False);
        for(var i=0;i<120;i++)motion.ApplyGroundGravity(1f/60);
        Assert.That(VoxelAddress.FromPosition(motion.Position,Size).ToAbsolute(Size),Is.EqualTo((7L,0L,2L)));
        Assert.That(motion.IsSupported,Is.True);
    }

    [Test]
    public void StairMotionDoesNotBypassAnActorOnTheNextTread()
    {
        var (body,_,world,_) = Fixture();
        var start = SpatialCoordinateMath.Translate(
            VoxelAddress.FromAbsolute(7,0,3,Size).Center,Size,.14,0,0);
        var clearance = new TerrainMotionSolver(world,(p,r)=>
            VoxelAddress.FromPosition(p,Size).ToAbsolute(Size).Z<3);
        var stairs = new PhysicalStairMotion(world,clearance);
        Assert.That(stairs.Advance(start,Vector2.UnitX,.2f,Radius,body),Is.EqualTo(start));
    }

    [Test]
    public void ShaftDoesNotGrantAutomaticVerticalWalking()
    {
        var (body,_,world,_) = Fixture();
        body.SetShaft(2,0,3);
        body.SetShaft(2,0,2);
        var start = VoxelAddress.FromAbsolute(2,0,3,Size).Center;
        var stairs = new PhysicalStairMotion(world,new TerrainMotionSolver(world));
        Assert.That(stairs.Advance(start,Vector2.UnitX,.2f,Radius,body),Is.EqualTo(start));
    }

    [Test]
    public void TerminalLandingAlignsWithoutForwardCorridor()
    {
        var (body,_,world,_) = Fixture();
        var start=VoxelAddress.FromAbsolute(9,0,1,Size).Center;
        var stairs=new PhysicalStairMotion(world,new TerrainMotionSolver(world));
        var position=start;
        for(var i=0;i<8;i++)
            position=stairs.Advance(position,Vector2.UnitX,.2f,Radius,body);
        Assert.That(position,Is.EqualTo(VoxelAddress.FromAbsolute(9,0,0,Size).Center));
    }

    private static void Walk(PhysicalPlayerMotion motion,TerrainMotionSolver clearance,
        InputState input,(long X,long Y,long Z) goal)
    {
        for(var i=0;i<100;i++)
        {
            if(VoxelAddress.FromPosition(motion.Position,Size).ToAbsolute(Size)==goal &&
               Math.Abs(motion.Position.Local.Z-(VoxelAddress.FromPosition(motion.Position,Size).Z+.5f))<.15f)
                return;
            var before=motion.Position;
            motion.MoveGround(input,0,.2f);
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(motion.Position,before,Size);
            Assert.That(Math.Sqrt(x*x+y*y+z*z),Is.LessThanOrEqualTo(.201));
            Assert.That(clearance.CanOccupy(motion.Position,Radius),Is.True);
            motion.ApplyGroundGravity(.1f);
        }
        Assert.Fail("Walking did not reach the opposite stair landing.");
    }

    private static (CelestialBodyState Body,SpatialManager Spatial,WorldVolumeQueries World,Region Region) Fixture()
    {
        var sphere=new SphereRegionShape(0,0,0,4);
        var body=new CelestialBodyState();
        var allocation=SegmentAllocation.Compute(sphere,new SessionConfig(Size,42,6),Size,new Random(42));
        StairGenerator.CarveStaircase(sphere,Size,body,allocation,6,0,3,0,1,
            CardinalDirection.East,connectPhysicalCells:true);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        var spatial=new SpatialManager(42){SegmentSizeTiles=Size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(Size));
        var world=new WorldVolumeQueries(Size,a=>spatial.CreateVolume(a,id=>id==region.Id?body:null));
        return (body,spatial,world,region);
    }

    [Test]
    public void AnatomicalStairStepHonoursEnvelopeAwareDynamicBlocker()
    {
        var (body,_,world,_)=Fixture();
        var start=SpatialCoordinateMath.Translate(VoxelAddress.FromAbsolute(7,0,3,Size).Center,Size,.32,0,0);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        var stairs=new PhysicalStairMotion(world,new TerrainMotionSolver(world));
        var advanced=stairs.Advance(start,Vector2.UnitX,.2f,shape,body);
        Assert.That(advanced,Is.Not.EqualTo(start));
        Assert.That(shape.CanOccupy(new TerrainMotionSolver(world),advanced),Is.True);
        var blocked=new PhysicalStairMotion(world,new TerrainMotionSolver(world,isEnvelopeBlocked:(pos,half)=>
            half.Z>.4f&&PhysicalSight.Difference(pos,start,Size).Z<-.001f));
        Assert.That(blocked.Advance(start,Vector2.UnitX,.2f,shape,body),Is.EqualTo(start));
    }
}
