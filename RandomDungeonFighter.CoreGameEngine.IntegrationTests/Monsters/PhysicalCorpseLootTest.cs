using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Monsters;

public sealed class PhysicalCorpseLootTest
{
    private sealed class MemoryStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken=default)=>Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc,CancellationToken cancellationToken=default)=>Task.CompletedTask;
    }

    [Test]
    public void FailedKeyPickupLeavesResourcesAndSuccessfulRetryTransfersExactlyOnce()
    {
        var player=new Character{Id=EntityId.New()};
        var hand=new BodyPartComponent(EntityId.New(),new("hand"),BodyPartType.Hand,.1,.1,.1);
        player.SetBodyParts(new[]{hand});
        var occupied=EntityId.New();hand.HeldItemId=occupied;
        var corpse=new MonsterInstance{IsDead=true,IsActive=true,State=MonsterState.Dead};
        corpse.SetPhysicalLocation(VoxelAddress.FromAbsolute(-1,2,3,8).Center,0,0,8);
        var key=new ItemInstance(new SchemaVersion(1),new DefinitionVersion("1.0"),EntityId.New(),EntityId.New())
            {Name="Key",OwnerCharacterId=corpse.Id};
        corpse.CarriedKeyId=key.ItemId;corpse.AddOwnedItem(key.ItemId);
        var chunk=new ResourceChunkEntity(new("mat_iron"),1,1,1,1,1,_=>3);
        corpse.AddResourceChunk(chunk);
        var storage=new ItemStorageService();storage.StoreItem(key);
        var characters=new CharacterService(new MemoryStore(),storage);
        characters.SetCurrentCharacterLocal(player);
        Assert.That(PhysicalCorpseLoot.Loot(corpse,characters),Is.EqualTo("No space"));
        Assert.That(corpse.CarriedKeyId,Is.EqualTo(key.ItemId));
        Assert.That(corpse.ResourceChunks,Has.Count.EqualTo(1));
        Assert.That(key.OwnerCharacterId,Is.EqualTo(corpse.Id));
        Assert.That(player.OwnedItemIds,Is.Empty);
        hand.HeldItemId=null;
        Assert.That(PhysicalCorpseLoot.Loot(corpse,characters),Is.EqualTo("Looted 2 item(s)"));
        Assert.That(PhysicalCorpseLoot.Loot(corpse,characters),Is.EqualTo("No accessible loot"));
        Assert.That(corpse.CarriedKeyId,Is.Null);
        Assert.That(corpse.ResourceChunks,Is.Empty);
        Assert.That(corpse.OwnedItemIds,Is.Empty);
        Assert.That(key.OwnerCharacterId,Is.EqualTo(player.Id));
        Assert.That(player.OwnedItemIds,Is.EquivalentTo(new[]{key.ItemId,chunk.Id}));
    }
}
