using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Networking;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

public sealed class PhysicalArenaBuilderTest
{
    private static MonsterInstance[] Opponents(int count)=>Enumerable.Range(0,count)
        .Select(_=>new MonsterInstance{CollisionRadius=.35f}).ToArray();

    [Test]
    public void PhysicalRoomHasClearInteriorFloorCeilingAndWallsWithNoPlanarSimulation()
    {
        var config=new ArenaConfig(RoomSize:20,MonsterCount:3);
        var session=PhysicalArenaBuilder.Build(config,EntityId.New(),Opponents(3));
        var size=session.Config.SegmentSizeTiles;
        var world=new WorldVolumeQueries(size,session.CreateVolume);
        Assert.That(session.IsArena,Is.True);
        Assert.That(SegmentSize.IsValid(size),Is.True);
        Assert.That(session.Map.Width,Is.EqualTo(1));
        var start=session.LastControllerSnapshot!.Physical!;
        var cell=VoxelAddress.FromPosition(start.Position,size);
        Assert.That(world.GetKind(cell),Is.EqualTo(SegmentTileKind.Open));
        var body=session.SphereDigStates.Values.Single();
        var room=body.GetStructureId(1,1,0);
        Assert.That(room,Is.GreaterThanOrEqualTo(0));
        Assert.That(body.GetStructureInfo(room),Is.Not.Null);
        for(var y=1;y<config.RoomSize-1;y++)
        for(var x=1;x<config.RoomSize-1;x++)
        for(var z=0;z<3;z++)
            Assert.That(body.GetStructureId(x,y,z),Is.EqualTo(room));
        Assert.That(world.IsSolid(cell.Offset(0,0,-1,size)),Is.True);
        Assert.That(world.IsSolid(cell.Offset(0,0,3,size)),Is.True);
        Assert.That(world.IsSolid(VoxelAddress.FromAbsolute(0,10,0,size)),Is.True);
        Assert.That(world.IsSolid(VoxelAddress.FromAbsolute(19,10,0,size)),Is.True);
        using var network=new MultiplayerManager();
        var controller=new GameSessionController(session,network);
        controller.RestoreSnapshot(session.LastControllerSnapshot);
        controller.EnablePhysicalMovement(world);
        Assert.That(controller.GetPhysicalPlayerView().Context,Is.EqualTo(PhysicalMovementContext.Underground));
        var wall=VoxelAddress.FromAbsolute(0,10,0,size);
        controller.HitPhysicalVoxel(wall,10000,1);
        Assert.That(world.IsSolid(wall),Is.True);
    }

    [Test]
    public void RepeatedSeedProducesSameDistinctSupportedSpawnCellsWithoutPublishingGlobalSession()
    {
        var original=GameSessionStore.Current;
        var config=new ArenaConfig(Seed:420,RoomSize:20,MonsterCount:30);
        var a=Opponents(30);var b=Opponents(30);
        var one=PhysicalArenaBuilder.Build(config,EntityId.New(),a);
        PhysicalArenaBuilder.Build(config,EntityId.New(),b);
        Assert.That(GameSessionStore.Current,Is.SameAs(original));
        Assert.That(a.Select(m=>m.Position),Is.EqualTo(b.Select(m=>m.Position)));
        Assert.That(a.Select(m=>m.Position).Distinct().Count(),Is.EqualTo(30));
        var world=new WorldVolumeQueries(one.Config.SegmentSizeTiles,one.CreateVolume);
        foreach(var m in a)
        {
            Assert.That(m.UsesPhysicalPosition,Is.True);
            Assert.That(world.HasSupport(SpatialCoordinateMath.Translate(m.Position,world.SegmentSize,0,0,-.5),0,0,-1),Is.True);
            Assert.That(m.Position,Is.Not.EqualTo(one.LastControllerSnapshot!.Physical!.Position));
        }
    }

    [TestCase(9,3)]
    [TestCase(61,3)]
    [TestCase(20,0)]
    [TestCase(20,101)]
    public void InvalidLegacySetupBoundsFailExplicitly(int room,int count)
        =>Assert.Throws<ArgumentException>(()=>PhysicalArenaBuilder.Build(new ArenaConfig(RoomSize:room,MonsterCount:count),
            EntityId.New(),Opponents(count)));

    [Test]
    public void OversubscribedArenaCannotSpawnOverlappingActors()
        =>Assert.Throws<InvalidOperationException>(()=>PhysicalArenaBuilder.Build(new ArenaConfig(RoomSize:10,MonsterCount:100),
            EntityId.New(),Opponents(100)));

    [Test]
    public void CandidateArenaPlacesPlayerAndOpponentsAtTheirOwnStandingHeight()
    {
        var config=new ArenaConfig(Seed:420,RoomSize:20,MonsterCount:3);
        var monsters=Opponents(3);
        var player=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.3f),Vector3.UnitZ);
        var opponent=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.2f,.45f),Vector3.UnitZ);
        var session=PhysicalArenaBuilder.Build(config,EntityId.New(),monsters,player,_=>opponent);
        Assert.That(session.LastControllerSnapshot!.Physical!.Position.Local.Z,Is.EqualTo(.3001f).Within(.0002));
        var solver=new TerrainMotionSolver(new WorldVolumeQueries(session.Config.SegmentSizeTiles,session.CreateVolume));
        foreach(var monster in monsters)
        {
            Assert.That(monster.Position.Local.Z,Is.EqualTo(.4501f).Within(.0002));
            Assert.That(opponent.CanOccupy(solver,monster.Position),Is.True);
        }
    }
}
