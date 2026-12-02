using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Mappers;

public sealed class PhysicalActorSaveRoundTripTest
{
    [Test]
    public void SplitSavePreservesPositionBossKeyRewardAndLivingDeathTimer()
    {
        var config=new SessionConfig(8,123,3,RoomCount:1,MinRoomCount:1,
            MinRoomSize:3,MaxRoomSize:3,MinDungeonLevels:1,MaxDungeonLevels:1);
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),config,1,1);
        var (bodyId,body)=session.SphereDigStates.First();
        var position=VoxelAddress.FromAbsolute(-11,3,4,8).Center;
        var key=EntityId.New();
        var boss=new MonsterInstance
        {
            Name="Saved boss",SpeciesId="orc_boss",MonsterTier=MonsterTier.Boss,
            CarriedKeyId=key,DeathState=new DeathState(),IsDead=false
        };
        boss.SetBodyParts(new SpeciesBodyGenerator().Generate(InitialSpeciesData.Orc.Definition,42));
        boss.SetPhysicalLocation(position,2,1,8);
        boss.DeathState!.CorpseIntegrity=27;
        boss.DeathState.ActiveTimers.Add(new DeathTimer
        {
            OrganType="Heart",Cause="Test",RemainingGameSeconds=37
        });
        boss.AddOwnedItem(key);
        var chunk=new ResourceChunkEntity(new DefinitionId("mat_iron"),1,1,1,.95,1)
            { Position=position };
        boss.AddResourceChunk(chunk);
        body.Monsters.Add(boss);
        var drop=new RandomDungeonFighter.CoreGameEngine.Monsters.DroppedItemEntity { ItemId=EntityId.New(),SourceSpeciesId="orc" };
        drop.SetPhysicalLocation(position,2,1,8);
        body.DroppedItems.Add(drop);
        var world=JsonSerializer.Deserialize<WorldSaveDocument>(
            JsonSerializer.Serialize(SaveGameSerializer.ToWorldDocument(session)))!;
        var restored=SaveGameSerializer.FromDocuments(SaveGameSerializer.ToSessionDocument(session),world)
            .SphereDigStates[bodyId];
        var actor=restored.Monsters.Single(m=>m.Id==boss.Id);
        Assert.That(actor.Position,Is.EqualTo(position));
        Assert.That(actor.DepthLevel,Is.EqualTo(2));
        Assert.That(actor.DungeonIndex,Is.EqualTo(1));
        Assert.That(actor.Name,Is.EqualTo(boss.Name));
        Assert.That(actor.BodyParts.Select(p=>(p.ComponentId,p.Attachment)),
            Is.EqualTo(boss.BodyParts.Select(p=>(p.ComponentId,p.Attachment))));
        Assert.That(actor.MonsterTier,Is.EqualTo(MonsterTier.Boss));
        Assert.That(actor.CarriedKeyId,Is.EqualTo(key));
        Assert.That(actor.OwnedItemIds,Does.Contain(key));
        Assert.That(actor.IsDead,Is.False);
        Assert.That(actor.DeathState!.CorpseIntegrity,Is.EqualTo(27));
        Assert.That(actor.DeathState!.ActiveTimers.Single().RemainingGameSeconds,Is.EqualTo(37));
        Assert.That(actor.ResourceChunks.Values.Single().Position,Is.EqualTo(position));
        var restoredDrop=restored.DroppedItems.Single(d=>d.ItemId==drop.ItemId);
        Assert.That(restoredDrop.Position,Is.EqualTo(position));
        Assert.That(restoredDrop.DepthLevel,Is.EqualTo(2));
        Assert.That(restoredDrop.DungeonIndex,Is.EqualTo(1));
        Assert.That(restoredDrop.UsesPhysicalPosition,Is.True);
    }
}
