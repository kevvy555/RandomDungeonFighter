using RandomDungeonFighter.CoreGameEngine.Monsters;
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
}
