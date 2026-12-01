using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class GameSessionTest
{
    [Test]
    public void ConnectedPhysicalGenerationDoesNotAllocateLegacySegmentsAndStreamsOnlyVolumes()
    {
        var id=EntityId.New();
        var config=new SessionConfig(64,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true};
        var session=GameSession.CreateOnCelestialBody(id,config,1,1);
        Assert.That(session.IsPhysicalOnly,Is.True);
        Assert.That(session.SegmentContent,Is.Null);
        Assert.That(session.Spatial!.TrackedSegmentCount,Is.Zero);
        Assert.That(session.World.Player.Id,Is.EqualTo(id));
        Assert.That(session.Map.Width,Is.EqualTo(1));
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        Assert.Throws<InvalidOperationException>(()=>controller.Update(InputState.None,.1f));
        using(var stream=new SpatialVolumeStream(session.Spatial,session.GetDigState))
        {
            controller.EnablePhysicalMovement(stream.Queries);
            stream.Update(controller.GetPhysicalPlayerView().Position);
            Assert.That(stream.ResidentCount,Is.GreaterThan(0));
            Assert.That(stream.ResidentAddresses.All(a=>session.Spatial.TryGetSegment(a)!.Content is null),Is.True);
            Assert.That(controller.GetPhysicalPlayerView().Context,Is.EqualTo(PhysicalMovementContext.Surface));
        }
        Assert.That(session.Spatial.TrackedSegmentCount,Is.Zero);
    }

    [Test]
    public void PhysicalSpeedShortcutIsBoundedAndSurvivesControllerReattachment()
    {
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),
            new SessionConfig(64,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true},1,1);
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        controller.EnablePhysicalMovement(new WorldVolumeQueries(64,session.CreateVolume));
        for(var i=0;i<30;i++)controller.AdjustWalkSpeed(1);
        Assert.That(controller.SpeedTilesPerSecond,Is.EqualTo(40));
        for(var i=0;i<30;i++)controller.AdjustWalkSpeed(-1);
        Assert.That(controller.SpeedTilesPerSecond,Is.EqualTo(2));
        controller.AdjustWalkSpeed(1);
        controller.SaveSnapshot();
        var reattached=new GameSessionController(session,network);
        reattached.RestoreSnapshot(session.LastControllerSnapshot!);
        Assert.That(reattached.SpeedTilesPerSecond,Is.EqualTo(4));
        Assert.That(reattached.GetPhysicalPlayerView().BodyId,Is.EqualTo(controller.GetPhysicalPlayerView().BodyId));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PhysicalFrameOnlySuspendsGravityForAcceptedConnectorMovement(bool shaft)
    {
        const int size=16;
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),
            new SessionConfig(size,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true},3,3);
        var (region,sphere)=session.Spatial!.FindAllSphereRegions().First();
        var origin=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,size);
        var (x,y,z)=VoxelAddress.FromPosition(origin,size).ToAbsolute(size);
        var body=new CelestialBodyState();
        body.SetRoom(x,y,z);
        for(var i=1;i<=3;i++)
            if(shaft)body.SetShaft(x,y,z+i);else body.SetRoom(x,y,z+i);
        session.SphereDigStates[region.Id]=body;
        var start=VoxelAddress.FromAbsolute(x,y,z+1,size).Center;
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            Physical=new PhysicalMovementSnapshot(start,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0)
        });
        controller.EnablePhysicalMovement(new WorldVolumeQueries(size,session.CreateVolume));

        controller.UpdatePhysical(InputState.None,1,.1f);
        var after=controller.GetPhysicalPlayerView().Position;
        var dz=SpatialCoordinateMath.RelativeTo(after,start,size).Z;
        if(shaft)
        {
            Assert.That(dz,Is.GreaterThan(0));
            Assert.That(controller.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Climbing));
            Assert.That(controller.IsPhysicalGrounded,Is.False);
        }
        else
        {
            Assert.That(dz,Is.LessThan(0));
            Assert.That(controller.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Falling));
        }
        for(var i=0;i<120;i++)
            controller.UpdatePhysical(InputState.None,shaft?0:1,1f/60);
        Assert.That(controller.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Grounded));
        Assert.That(controller.IsPhysicalGrounded,Is.True);
        Assert.That(VoxelAddress.FromPosition(controller.GetPhysicalPlayerView().Position,size).ToAbsolute(size),
            Is.EqualTo((x,y,z)));
    }

    [Test]
    public void PhysicalJumpResumesFromSavedVelocityAndRequiresNewPressAfterLanding()
    {
        const int size=16;
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),
            new SessionConfig(size,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1)
            {UseConnectedPhysicalStairs=true},3,3);
        var (region,sphere)=session.Spatial!.FindAllSphereRegions().First();
        var origin=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,size);
        var (x,y,z)=VoxelAddress.FromPosition(origin,size).ToAbsolute(size);
        var body=new CelestialBodyState();
        for(var dx=-4;dx<=4;dx++)
        for(var dy=-6;dy<=6;dy++)
        for(var dz=0;dz<=2;dz++)body.SetRoom(x+dx,y+dy,z+dz);
        session.SphereDigStates[region.Id]=body;
        var start=SpatialCoordinateMath.Translate(VoxelAddress.FromAbsolute(x,y,z,size).Center,size,0,0,-.1499);
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            Physical=new PhysicalMovementSnapshot(start,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0)
        });
        var queries=new WorldVolumeQueries(size,session.CreateVolume);
        controller.EnablePhysicalMovement(queries);
        var jump=InputState.None with {Up=true,Jump=true};
        controller.UpdatePhysical(jump,0,.05f);
        Assert.That(controller.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Jumping));
        controller.SaveSnapshot();
        var saved=session.LastControllerSnapshot!.Physical!;
        Assert.That(saved.Jump!.UpwardSpeed,Is.GreaterThan(0));
        Assert.That(saved.Jump.HorizontalSpeed,Is.GreaterThan(0));
        var resumed=new GameSessionController(session,network);
        resumed.RestoreSnapshot(session.LastControllerSnapshot);
        resumed.EnablePhysicalMovement(queries);
        resumed.SaveSnapshot();
        Assert.That(session.LastControllerSnapshot!.Physical!.Jump!.UpwardSpeed,Is.EqualTo(saved.Jump.UpwardSpeed));
        Assert.That(resumed.GetPhysicalPlayerView().Position,Is.EqualTo(saved.Position));
        for(var i=0;i<60;i++)resumed.UpdatePhysical(jump,0,1f/60);
        Assert.That(resumed.IsJumping,Is.False);
        Assert.That(resumed.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Grounded));
        resumed.UpdatePhysical(InputState.None,0,.01f);
        resumed.UpdatePhysical(jump,0,.05f);
        Assert.That(resumed.PhysicalMotionState,Is.EqualTo(PhysicalGroundState.Jumping));
    }

    [Test]
    public void LegacyCelestialGenerationRetainsFullPlanarBacking()
    {
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),
            new SessionConfig(64,42,6,RoomCount:1,MinRoomCount:0,MaxDungeonLevels:1),1,1);
        Assert.That(session.IsPhysicalOnly,Is.False);
        Assert.That(session.SegmentContent,Is.Not.Null);
        Assert.That(session.Map.Width,Is.EqualTo(64));
        Assert.That(session.Spatial!.TrackedSegmentCount,Is.GreaterThan(1));
    }
}
