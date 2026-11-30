using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterLifecycleTest
{
    private string _directory = null!;
    private PhysicalMonsterLifecycle _lifecycle = null!;

    [SetUp]
    public void SetUp()
    {
        _directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        var definitions=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),
            new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(_directory,"parts.json"))));
        _lifecycle=new PhysicalMonsterLifecycle(definitions);
    }

    [TearDown]
    public void CleanUp() => Directory.Delete(_directory,true);

    [Test]
    public void BossCompletionAndLootAreOnceOnlyAndScopedToBody()
    {
        var body=new CelestialBodyState();
        var other=new CelestialBodyState();
        var boss=DeadActor(-1);
        boss.MonsterTier=MonsterTier.Boss;
        boss.CarriedKeyId=EntityId.New();
        var key=boss.CarriedKeyId.Value;
        var scenario=Scenario(boss);
        var unrelated=Scenario(DeadActor(-1));
        body.DungeonScenarios.Add(0,scenario);
        other.DungeonScenarios.Add(0,unrelated);
        body.Monsters.Add(boss);
        var player=new Character();
        var world=World(body);
        var rng=new Random(41);
        _lifecycle.CompleteDeaths(body,world,player,123,rng);
        Assert.That(body.Monsters,Is.Empty);
        Assert.That(body.DeadMonsters.Single(),Is.SameAs(boss));
        Assert.That(boss.IsActive,Is.True);
        Assert.That(boss.DeathState!.DeathGameTime,Is.EqualTo(123));
        Assert.That(scenario.IsCompleted,Is.True);
        Assert.That(unrelated.IsCompleted,Is.False);
        Assert.That(player.CompletedDungeons.Count,Is.EqualTo(1));
        var chunks=boss.ResourceChunks.Values.ToArray();
        Assert.That(chunks,Is.Not.Empty);
        Assert.That(chunks.All(c=>c.Mass>0),Is.True);
        _lifecycle.CompleteDeaths(body,world,player,124,rng);
        Assert.That(boss.ResourceChunks.Values,Is.EquivalentTo(chunks));
        Assert.That(player.CompletedDungeons.Count,Is.EqualTo(1));

        boss.IsActive=false;
        _lifecycle.CompleteDeaths(body,world,player,125,rng);
        Assert.That(body.DeadMonsters,Is.Empty);
        Assert.That(body.ResourceChunks,Is.EquivalentTo(chunks));
        var drop=body.DroppedItems.Single();
        Assert.That(drop.ItemId,Is.EqualTo(key));
        Assert.That(drop.UsesPhysicalPosition,Is.True);
        Assert.That(drop.Position,Is.EqualTo(boss.Position));
        _lifecycle.CompleteDeaths(body,world,player,126,rng);
        Assert.That(body.DroppedItems.Count,Is.EqualTo(1));
        Assert.That(body.ResourceChunks.Count,Is.EqualTo(chunks.Length));
    }

    [Test]
    public void FourthCorpseMovesToSupportedAdjacentCellAndStackUpdates()
    {
        var body=new CelestialBodyState();
        body.SetRoom(-1,2,3);
        body.SetRoom(0,2,3);
        var world=World(body);
        var rng=new Random(1);
        for(var i=0;i<4;i++)
        {
            body.Monsters.Add(DeadActor(-1));
            _lifecycle.CompleteDeaths(body,world,null,i,rng);
        }
        Assert.That(body.DeadMonsters.Count,Is.EqualTo(4));
        Assert.That(body.DeadMonsters.Take(3).All(c=>c.DeathState!.StackHeight==3),Is.True);
        var fourth=body.DeadMonsters.Last();
        Assert.That(VoxelAddress.FromPosition(fourth.Position,8).ToAbsolute(8),Is.EqualTo((0L,2L,3L)));
        Assert.That(fourth.DeathState!.StackHeight,Is.EqualTo(1));
        body.DeadMonsters[0].IsActive=false;
        _lifecycle.CompleteDeaths(body,world,null,5,rng);
        Assert.That(body.DeadMonsters.Take(2).All(c=>c.DeathState!.StackHeight==2),Is.True);
    }

    private static MonsterInstance DeadActor(long x)
    {
        var actor=new MonsterInstance { IsDead=true, State=MonsterState.Dead };
        actor.SetPhysicalLocation(VoxelAddress.FromAbsolute(x,2,3,8).Center,0,0,8);
        return actor;
    }

    private static DungeonScenario Scenario(MonsterInstance boss)
    {
        var objective=new DungeonObjective(ObjectiveType.KillBoss,7,"Kill boss") { TargetMonsterId=boss.Id };
        objective.Activate();
        return new DungeonScenario(0,"Lair",DungeonTheme.OrcLair,4,objective,
            new Dictionary<int,RoomType>{{7,RoomType.Boss}}) { BossSpawned=true };
    }

    private static WorldVolumeQueries World(CelestialBodyState body) =>
        new(8,a=>new CelestialSegmentVolume(a,8,new SphereRegionShape(0,0,0,10),body));
}
