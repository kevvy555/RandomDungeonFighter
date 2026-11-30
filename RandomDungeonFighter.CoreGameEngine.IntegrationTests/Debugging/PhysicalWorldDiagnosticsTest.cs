using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Debugging;

public sealed class PhysicalWorldDiagnosticsTest
{
    [Test]
    public void InspectionUsesActualVisionAndCollisionWithoutMutatingActorOrWorld()
    {
        const int size=8;
        var shape=new SphereRegionShape(0,0,0,4);
        var region=new Region(Guid.NewGuid(),"Body",RegionType.CelestialBody,shape.BoundingBox,42,shape:shape);
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        for(var x=1;x<=4;x++)body.SetRoom(x,1,2);
        var position=VoxelAddress.FromAbsolute(4,1,2,size).Center;
        var session=GameSession.CreatePhysicalCarrier(EntityId.New(),new SessionConfig(size,42,6),spatial,position);
        session.SphereDigStates.Add(region.Id,body);
        var monster=new MonsterInstance{IsActive=true,State=MonsterState.Alive,VisionRange=10,VisionArcDegrees=90,
            FacingAngle=MathF.PI/2,CollisionRadius=.25f};
        monster.SetPhysicalLocation(VoxelAddress.FromAbsolute(1,1,2,size).Center,0,0,size);
        body.Monsters.Add(monster);
        var queries=new WorldVolumeQueries(size,session.CreateVolume);
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        controller.RestoreSnapshot(new ControllerSnapshot
        {Physical=new(position,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0)});
        controller.EnablePhysicalMovement(queries);
        var before=monster.Position;
        var visible=PhysicalWorldDiagnostics.Capture(controller,queries,true);
        Assert.That(visible.Actors.Single().CanSeePlayer,Is.True);
        Assert.That(visible.Actors.Single().Radius,Is.EqualTo(.25f));
        body.UndoDug(2,1,2);
        Assert.That(PhysicalWorldDiagnostics.Capture(controller,queries,true).Actors.Single().CanSeePlayer,Is.False);
        Assert.That(PhysicalWorldDiagnostics.Capture(controller,queries,false).Actors.Single().CanSeePlayer,Is.Null);
        Assert.That(monster.Position,Is.EqualTo(before));
        Assert.That(controller.GetPhysicalPlayerView().Position,Is.EqualTo(position));
        Assert.That(spatial.TrackedSegmentCount,Is.Zero);
    }
}
