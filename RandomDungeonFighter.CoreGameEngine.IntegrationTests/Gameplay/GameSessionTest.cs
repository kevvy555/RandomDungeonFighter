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
