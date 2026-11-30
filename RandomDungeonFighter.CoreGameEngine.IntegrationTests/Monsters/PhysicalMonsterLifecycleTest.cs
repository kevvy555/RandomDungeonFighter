using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalMonsterLifecycleTest
{
    private string _directory = null!;
    private PhysicalMonsterLifecycle _lifecycle = null!;
    private IDefinitionStore _definitions = null!;

    [SetUp]
    public void SetUp()
    {
        _directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        var definitions=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),
            new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(_directory,"parts.json"))));
        _definitions=definitions;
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

    [Test]
    public void DeathAndCorpseDestructionReleaseStoredEquipmentAndNestedContentsExactlyOnce()
    {
        var body=new CelestialBodyState();var actor=DeadActor(-1);
        var torso=new BodyPartComponent(EntityId.New(),new("Torso"),BodyPartType.Torso,.2,.3,.2);
        var hand=new BodyPartComponent(EntityId.New(),new("Hand"),BodyPartType.Hand,.1,.1,.1);
        actor.SetBodyParts(new[]{torso,hand});
        ItemInstance MakeItem()
        {
            var part=new ItemPartComponent(EntityId.New(),new("part"),new("mat_iron"),50,50,
                Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.1,.1);
            var item=new ItemInstance(new SchemaVersion(1),new DefinitionVersion("1.0"),EntityId.New(),part.PartId)
                {OwnerCharacterId=actor.Id};
            item.Parts.Add(part.PartId,part);
            return item;
        }
        var weapon=MakeItem();var bag=MakeItem();var child=MakeItem();
        var compartment=new Compartment{SourcePartId=bag.RootPartId,MaxVolume=10,MaxWeight=10};
        compartment.Contents.Add(child.ItemId);bag.Parts[bag.RootPartId].Compartment=compartment;
        hand.HeldItemId=weapon.ItemId;
        torso.WornItems.Add(new WornItemEntry{ItemId=bag.ItemId,ItemPartId=bag.RootPartId});
        foreach(var item in new[]{weapon,bag,child})actor.AddOwnedItem(item.ItemId);
        var store=new ItemStorageService();store.StoreItems(new[]{weapon,bag,child});
        var lifecycle=new PhysicalMonsterLifecycle(_definitions,store);
        body.Monsters.Add(actor);
        lifecycle.CompleteDeaths(body,World(body),null,1,new Random(1));
        Assert.That(body.DroppedItems.Single().ItemId,Is.EqualTo(weapon.ItemId));
        Assert.That(weapon.OwnerCharacterId,Is.Null);
        Assert.That(bag.OwnerCharacterId,Is.EqualTo(actor.Id));
        actor.IsActive=false;
        lifecycle.CompleteDeaths(body,World(body),null,2,new Random(1));
        lifecycle.CompleteDeaths(body,World(body),null,3,new Random(1));
        Assert.That(body.DeadMonsters,Is.Empty);
        Assert.That(body.DroppedItems.Select(d=>d.ItemId),Is.EquivalentTo(new[]{weapon.ItemId,bag.ItemId}));
        Assert.That(bag.OwnerCharacterId,Is.Null);
        Assert.That(child.OwnerCharacterId,Is.Null);
        Assert.That(compartment.Contents,Does.Contain(child.ItemId));
        Assert.That(actor.OwnedItemIds,Is.Empty);
    }

    [Test]
    public void HeldLimbDropsWithIdentityAtDeathAndIsNotDuplicatedAtDestruction()
    {
        var actor=DeadActor(-1);actor.IsDead=false;
        var hand=new BodyPartComponent(EntityId.New(),new("hand"),BodyPartType.Hand,.1,.1,.1);
        actor.SetBodyParts(new[]{hand});
        var limb=new HeldBodyPart{ObjectId=EntityId.New(),PartType=BodyPartType.Hand,PrimaryMaterialId=new("mat_iron"),
            Width=.1,Height=.2,Depth=.1,DetachedMass=2,GameSecondsCreated=5};
        Assert.That(actor.TryHoldBodyPart(limb),Is.True);
        actor.IsDead=true;
        var body=new CelestialBodyState();body.Monsters.Add(actor);
        var world=World(body);var rng=new Random(1);
        _lifecycle.CompleteDeaths(body,world,null,10,rng);
        Assert.That(body.PlacedObjects.Single().ObjectId,Is.EqualTo(limb.ObjectId.Value));
        Assert.That(body.PlacedObjects.Single().Mass,Is.EqualTo(2));
        Assert.That(actor.HeldBodyParts,Is.Empty);
        actor.IsActive=false;_lifecycle.CompleteDeaths(body,world,null,20,rng);
        Assert.That(body.DeadMonsters,Is.Empty);
        Assert.That(body.PlacedObjects,Has.Count.EqualTo(1));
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
