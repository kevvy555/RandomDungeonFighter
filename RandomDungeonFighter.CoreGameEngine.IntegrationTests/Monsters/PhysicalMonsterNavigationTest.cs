using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterNavigationTest
{
    private static SpatialCoordinate At(int x,int y,int z=2)=>VoxelAddress.FromAbsolute(x,y,z,8).Center;
    private static MonsterInstance Actor(int x,int y,int z=2)
    {
        var m=new MonsterInstance{IsActive=true,Tier=SimulationTier.Full,Behavior=AiBehavior.Chase,
            CollisionRadius=.35f,StaminaMax=100,StaminaCurrent=100,SpeedTilesPerSecond=3};
        m.SetPhysicalLocation(At(x,y,z),0,0,8);
        return m;
    }
    private static PhysicalMonsterNavigation Navigation(CelestialBodyState body)=>
        new(new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body)),body);

    [Test]
    public void CorridorWanderUsesOnlySupportedCardinalNeighbor()
    {
        var body=new CelestialBodyState();
        body.SetRoom(2,2,2);body.SetRoom(3,2,2);body.SetStairs(2,3,2);body.SetRoom(3,3,2);
        var m=Actor(2,2);m.IsCorridorSpawn=true;var nav=Navigation(body);
        for(var i=0;i<10;i++)
        {
            var route=nav.CorridorWander(m,new Random(i));
            Assert.That(route,Is.EqualTo(new[]{nav.Cell(At(2,2)),nav.Cell(At(3,2))}));
        }
    }

    [Test]
    public void AllyOnlyBlocksAttackBetweenAttackerAndTargetOnSameElevation()
    {
        var body=new CelestialBodyState();var m=Actor(2,2);var ally=Actor(3,2);
        body.Monsters.AddRange(new[]{m,ally});
        var nav=Navigation(body);
        Assert.That(nav.AllyBlocks(m,At(4,2)),Is.True);
        ally.Position=At(3,2,3);
        Assert.That(nav.AllyBlocks(m,At(4,2)),Is.False);
        ally.Position=At(5,2);
        Assert.That(nav.AllyBlocks(m,At(4,2)),Is.False);
        ally.Position=At(3,2);ally.IsActive=false;
        Assert.That(nav.AllyBlocks(m,At(4,2)),Is.False);
    }

    [Test]
    public void StalePathCannotMoveIntoNewConnectorOrDifferentFloor()
    {
        var body=new CelestialBodyState();
        body.SetRoom(2,2,2);body.SetRoom(3,2,2);
        var m=Actor(2,2);var nav=Navigation(body);
        var goal=nav.Cell(At(3,2));
        Assert.That(nav.Find(m,goal,true),Is.Not.Null);
        body.SetStairs(3,2,2);
        var start=m.Position;
        Assert.That(nav.TryMove(m,goal,At(7,7),.35f,1),Is.False);
        Assert.That(nav.TryMove(m,nav.Cell(At(2,2,3)),At(7,7),.35f,1),Is.False);
        Assert.That(m.Position,Is.EqualTo(start));
    }

    [Test]
    public void DirectChaseCannotCrossRockEvenWhenTargetIsReachableElsewhere()
    {
        var body=new CelestialBodyState();body.SetRoom(2,2,2);body.SetRoom(4,2,2);
        var m=Actor(2,2);var nav=Navigation(body);
        nav.TryDirectChase(m,At(4,2),At(7,7),.35f,2);
        Assert.That(nav.Cell(m.Position),Is.EqualTo(nav.Cell(At(2,2))));
    }
    [Test]
    public void DoorStrikeTargetsActualObstructionAndDoesNotCreateOrphanSwing()
    {
        var body=new CelestialBodyState();
        for(var x=1;x<=5;x++)for(var y=0;y<=5;y++)body.SetRoom(x,y,2);
        DoorInstance Door(int x,int y)=>new(EntityId.New())
        {
            Position=new SpatialCoordinate(x,y,2,0,0,0),Width=1,IsLocked=true,
            Durability=100,MaxDurability=100,MaterialId=new DefinitionId("mat_wood"),
            FaceDirection=CardinalDirection.North,HingeSide=DoorHingeSide.Left
        };
        var unrelated=Door(3,3);body.Doors.AddDoor(unrelated);
        var m=Actor(2,4);m.AttackRange=3;
        var nav=Navigation(body);
        Assert.That(nav.TryAttackDoor(m,At(2,0)),Is.False);
        var blocking=Door(2,3);body.Doors.AddDoor(blocking);
        var durability=blocking.Durability;
        Assert.That(nav.TryAttackDoor(m,At(2,0)),Is.True);
        Assert.That(blocking.Durability,Is.LessThan(durability));
        Assert.That(unrelated.Durability,Is.EqualTo(100));
        Assert.That(m.StaminaCurrent,Is.EqualTo(90));
        Assert.That(m.SwingTimer,Is.Zero);
        Assert.That(nav.TryAttackDoor(m,At(2,0)),Is.False);
    }

    [Test]
    public void AnatomicalNavigationAndMovementUseTheSameStandingHeight()
    {
        var body=new CelestialBodyState();
        body.SetRoom(2,2,2);body.SetRoom(3,2,2);body.SetRoom(4,2,2);
        var m=Actor(2,2);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitZ);
        m.Position=SpatialCoordinateMath.Translate(At(2,2),8,0,0,-.0499);
        body.Monsters.Add(m);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
        var nav=new PhysicalMonsterNavigation(world,body,resolveShape:_=>shape);
        var goal=nav.Cell(At(3,2));
        Assert.That(nav.Find(m,goal,false),Is.Not.Null);
        nav.TryMove(m,goal,At(7,7),shape,1);
        Assert.That(nav.Cell(m.Position),Is.EqualTo(goal));
        Assert.That(m.Position.Local.Z,Is.EqualTo(2.4501f).Within(.001f));
        Assert.That(shape.CanOccupy(new TerrainMotionSolver(world),m.Position),Is.True);
        nav.TryDirectChase(m,At(4,2),At(7,7),shape,1);
        Assert.That(nav.Cell(m.Position),Is.EqualTo(nav.Cell(At(4,2))));
        Assert.That(m.Position.Local.Z,Is.EqualTo(2.4501f).Within(.001f));
    }

    [Test]
    public void OversizedAnatomicalMonsterCannotPlanOrMoveThroughOneVoxelHighRoom()
    {
        var body=new CelestialBodyState();
        body.SetRoom(2,2,2);body.SetRoom(2,2,3);body.SetRoom(3,2,2);
        var m=Actor(2,2);
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.65f),Vector3.UnitZ);
        m.Position=SpatialCoordinateMath.Translate(At(2,2),8,0,0,.1501);
        var nav=new PhysicalMonsterNavigation(
            new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body)),body,
            resolveShape:_=>shape);
        var goal=nav.Cell(At(3,2));var before=m.Position;
        Assert.That(nav.Find(m,goal,false),Is.Null);
        Assert.That(nav.TryMove(m,goal,At(7,7),shape,1),Is.False);
        Assert.That(nav.TryDirectChase(m,At(3,2),At(7,7),shape,1),Is.False);
        Assert.That(m.Position,Is.EqualTo(before));
    }
}
