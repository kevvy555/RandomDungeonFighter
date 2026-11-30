using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services;

public sealed class CharacterServiceTest
{
    [Test]
    public void PickupWithoutCharacterIsRejected()
    {
        var storage = new ItemStorageService();
        var service = new CharacterService(new EmptyStore(), storage);
        var item = new ItemInstance(new SchemaVersion(1), default, EntityId.New(), EntityId.New());
        Assert.That(service.TryStorePickedUpItem(item), Is.False);
        Assert.That(storage.GetItem(item.ItemId), Is.Null);
    }

    [Test]
    public async Task AwaitedSelectionIsPersistedBeforePublishing()
    {
        var store = new SelectionStore();
        var service = new CharacterService(store, new ItemStorageService());
        var character = new Character { Id = EntityId.New(), Name = "Current" };
        await service.SetCurrentCharacterAsync(character);
        Assert.That(store.Document.CurrentCharacterId, Is.EqualTo(character.Id.Value));
        Assert.That(service.CurrentCharacter, Is.SameAs(character));
    }

    [Test]
    public void FailedAwaitedSelectionDoesNotReplaceCurrentCharacter()
    {
        var store = new SelectionStore { Fail = true };
        var service = new CharacterService(store, new ItemStorageService());
        var previous = new Character { Id = EntityId.New(), Name = "Previous" };
        service.SetCurrentCharacterLocal(previous);
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SetCurrentCharacterAsync(new Character { Id = EntityId.New(), Name = "New" }));
        Assert.That(service.CurrentCharacter, Is.SameAs(previous));
    }

    private static ItemInstance MakeItem(bool container = false)
    {
        var part = new ItemPartComponent(EntityId.New(), new("part"), new("mat_iron"), 50, 50,
            Transform3D.Identity, new DurabilityState(1), new InstabilityState(0), .1, .1, .1, _ => 100);
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1.0"), EntityId.New(), part.PartId);
        item.Parts.Add(part.PartId, part);
        if (container) part.Compartment = new Compartment
        {
            SourcePartId = part.PartId, MaxVolume = 10, MaxWeight = 10
        };
        return item;
    }

    private static (CharacterService Service, Character Character, ItemInstance Bag, ItemInstance Child) Setup()
    {
        var store = new ItemStorageService();
        var character = new Character { Id = EntityId.New() };
        character.SetBodyParts(new[] { new BodyPartComponent(EntityId.New(), new("Hand"), BodyPartType.Hand, .1, .1, .1) });
        var bag = MakeItem(true);
        var child = MakeItem();
        var compartment = bag.Parts[bag.RootPartId].Compartment!;
        compartment.Contents.Add(child.ItemId);
        compartment.CurrentVolume = 1;
        compartment.CurrentWeight = .1;
        store.StoreItems(new[] { bag, child });
        var service = new CharacterService(new EmptyStore(), store);
        service.SetCurrentCharacterLocal(character);
        return (service, character, bag, child);
    }

    [Test]
    public void LoadedContainerPickupDropAndRepickupTransferAllOwnership()
    {
        var (service, character, bag, child) = Setup();
        Assert.That(service.TryStorePickedUpItem(bag), Is.True);
        Assert.That(character.OwnsItem(bag.ItemId), Is.True);
        Assert.That(character.OwnsItem(child.ItemId), Is.True);
        Assert.That(child.OwnerCharacterId, Is.EqualTo(character.Id));
        Assert.That(service.TryReleaseItemForDrop(bag.ItemId), Is.True);
        Assert.That(character.OwnsItem(bag.ItemId), Is.False);
        Assert.That(character.OwnsItem(child.ItemId), Is.False);
        Assert.That(bag.OwnerCharacterId, Is.Null);
        Assert.That(child.OwnerCharacterId, Is.Null);
        Assert.That(bag.Parts[bag.RootPartId].Compartment!.Contents, Does.Contain(child.ItemId));
        Assert.That(service.GetItem(child.ItemId), Is.SameAs(child));
        Assert.That(service.TryStorePickedUpItem(bag), Is.True);
        Assert.That(character.OwnsItem(child.ItemId), Is.True);
    }

    [Test]
    public void FailedPickupLeavesEntireTreeUnowned()
    {
        var (service, character, bag, child) = Setup();
        Assert.That(character.TryHoldItem(EntityId.New()), Is.True);
        Assert.That(service.TryStorePickedUpItem(bag), Is.False);
        Assert.That(character.OwnsItem(bag.ItemId), Is.False);
        Assert.That(character.OwnsItem(child.ItemId), Is.False);
        Assert.That(bag.OwnerCharacterId, Is.Null);
        Assert.That(child.OwnerCharacterId, Is.Null);
    }

    [Test]
    public void ForeignChildOwnerRejectsPickupBeforeChangingRoot()
    {
        var (service, character, bag, child) = Setup();
        var foreign = EntityId.New();
        child.OwnerCharacterId = foreign;
        Assert.That(service.TryStorePickedUpItem(bag), Is.False);
        Assert.That(bag.OwnerCharacterId, Is.Null);
        Assert.That(child.OwnerCharacterId, Is.EqualTo(foreign));
        Assert.That(character.OwnsItem(bag.ItemId), Is.False);
    }

    [Test]
    public void EquipExtractsNestedItemBeforeReleasingFormerContainer()
    {
        var (service,character,bag,child)=Setup();
        Assert.That(service.TryStorePickedUpItem(bag),Is.True);
        var result=service.Dispatcher.Dispatch<EquipmentCommandResult>(new EquipItemCommand(character.Id,child.ItemId));
        Assert.That(result.Success,Is.True,result.Error);
        Assert.That(character.MainHandItemId,Is.EqualTo(child.ItemId));
        Assert.That(character.OwnsItem(bag.ItemId),Is.True);
        var compartment=bag.Parts[bag.RootPartId].Compartment!;
        Assert.That(compartment.Contents,Is.Empty);
        Assert.That(compartment.CurrentVolume,Is.Zero.Within(1e-9));
        Assert.That(compartment.CurrentWeight,Is.Zero.Within(1e-9));
    }

    [Test]
    public void InaccessibleContainerRejectsEquipWithoutChangingGrip()
    {
        var (service,character,bag,child)=Setup();
        Assert.That(service.TryStorePickedUpItem(bag),Is.True);
        character.TryReleaseItem(bag.ItemId);
        var occupied=EntityId.New();
        character.TryHoldItem(occupied);
        var result=service.Dispatcher.Dispatch<EquipmentCommandResult>(new EquipItemCommand(character.Id,child.ItemId));
        Assert.That(result.Success,Is.False);
        Assert.That(character.MainHandItemId,Is.EqualTo(occupied));
        Assert.That(bag.Parts[bag.RootPartId].Compartment!.Contents,Does.Contain(child.ItemId));
    }

    [Test]
    public void DeleteRejectsLoadedContainerAndRemovesNestedReference()
    {
        var (service,character,bag,child)=Setup();
        Assert.That(service.TryStorePickedUpItem(bag),Is.True);
        Assert.That(service.TryDeleteInventoryObject(bag.ItemId),Is.False);
        Assert.That(service.TryDeleteInventoryObject(child.ItemId),Is.True);
        Assert.That(service.GetItem(child.ItemId),Is.Null);
        Assert.That(character.OwnsItem(child.ItemId),Is.False);
        Assert.That(bag.Parts[bag.RootPartId].Compartment!.Contents,Is.Empty);
        Assert.That(service.TryDeleteInventoryObject(bag.ItemId),Is.True);
        Assert.That(character.MainHandItemId,Is.Null);
        Assert.That(character.OwnedItemIds,Is.Empty);
        Assert.That(service.TryDeleteInventoryObject(bag.ItemId),Is.False);
    }

    [Test]
    public void MaterialDeletionAffectsOnlySelectedGroupAndNotRepeatedly()
    {
        var (service,character,_,_)=Setup();
        var iron=new DefinitionId("mat_iron");
        var copper=new DefinitionId("mat_copper");
        var a=new ResourceChunkEntity(iron,1,1,1,1,1,_=>1);
        var b=new ResourceChunkEntity(iron,1,1,1,.5,1,_=>1);
        var other=new ResourceChunkEntity(copper,1,1,1,1,1,_=>1);
        character.AddResourceChunk(a);character.AddResourceChunk(b);character.AddResourceChunk(other);
        Assert.That(service.TryDeleteMaterial(iron),Is.True);
        Assert.That(character.ResourceChunks.Keys,Is.EquivalentTo(new[]{other.Id}));
        Assert.That(character.OwnedItemIds,Is.EquivalentTo(new[]{other.Id}));
        Assert.That(service.TryDeleteMaterial(iron),Is.False);
    }

    [Test]
    public void PhysicalPickupRejectsNestedProxyAndRepeatedWorldTransfer()
    {
        var (service,character,bag,child)=Setup();
        Assert.That(service.TryStoreWorldItem(child),Is.False);
        Assert.That(character.OwnedItemIds,Is.Empty);
        Assert.That(service.TryStoreWorldItem(bag),Is.True);
        Assert.That(service.TryStoreWorldItem(bag),Is.False);
        Assert.That(character.OwnedItemIds,Is.EquivalentTo(new[]{bag.ItemId,child.ItemId}));
        Assert.That(service.TryReleaseItemForDrop(bag.ItemId),Is.True);
        Assert.That(service.TryStoreWorldItem(bag),Is.True);
        Assert.That(child.OwnerCharacterId,Is.EqualTo(character.Id));
    }

    [Test]
    public void PhysicalPickupRejectsSharedChildAcrossIndependentContainers()
    {
        var (service,character,bag,child)=Setup();
        var other=MakeItem(true);
        other.Parts[other.RootPartId].Compartment!.Contents.Add(child.ItemId);
        service.ItemStorage.StoreItem(other);
        Assert.That(service.TryStoreWorldItem(bag),Is.False);
        Assert.That(character.OwnedItemIds,Is.Empty);
        Assert.That(child.OwnerCharacterId,Is.Null);
    }

    [Test]
    public void RepeatedResourcePickupCannotMergeMassTwice()
    {
        var (service,character,_,_)=Setup();
        var first=new ResourceChunkEntity(new("mat_iron"),1,1,1,.9,1,_=>2);
        var second=new ResourceChunkEntity(new("mat_iron"),1,1,1,.95,1,_=>2);
        Assert.That(service.AddResourceChunkToCurrentCharacter(first),Is.True);
        Assert.That(service.AddResourceChunkToCurrentCharacter(first),Is.False);
        Assert.That(service.AddResourceChunkToCurrentCharacter(second),Is.True);
        Assert.That(second.IsActive,Is.False);
        Assert.That(service.AddResourceChunkToCurrentCharacter(second),Is.False);
        Assert.That(character.ResourceChunks.Count,Is.EqualTo(1));
        Assert.That(first.Mass,Is.EqualTo(4).Within(1e-8));
        Assert.That(first.Purity,Is.EqualTo(.925).Within(1e-8));
    }

    [Test]
    public void InaccessibleNestedKeyLeavesDoorLockedThenAccessibleRetryConsumesExactlyOnce()
    {
        var (service,character,bag,key)=Setup();
        Assert.That(service.TryStoreWorldItem(bag),Is.True);
        var door=new RandomDungeonFighter.CoreGameEngine.Doors.DoorInstance(EntityId.New())
        {IsLocked=true,LinkedKeyId=key.ItemId};
        var manager=new RandomDungeonFighter.CoreGameEngine.Doors.DoorManager();
        manager.AddDoor(door);
        character.TryReleaseItem(bag.ItemId);
        Assert.That(manager.UnlockDoor(door.DoorId,key.ItemId,()=>service.TryDeleteInventoryObject(key.ItemId)),Is.False);
        Assert.That(door.IsLocked,Is.True);
        Assert.That(service.GetItem(key.ItemId),Is.SameAs(key));
        Assert.That(character.TryHoldItem(bag.ItemId),Is.True);
        Assert.That(manager.UnlockDoor(door.DoorId,key.ItemId,()=>service.TryDeleteInventoryObject(key.ItemId)),Is.True);
        Assert.That(door.IsLocked,Is.False);
        Assert.That(service.GetItem(key.ItemId),Is.Null);
        Assert.That(bag.Parts[bag.RootPartId].Compartment!.Contents,Is.Empty);
        Assert.That(manager.UnlockDoor(door.DoorId,key.ItemId,()=>throw new InvalidOperationException()),Is.False);
    }

    private sealed class SelectionStore : ICharacterStore
    {
        public CharactersDocument Document { get; private set; } = new();
        public bool Fail { get; init; }
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument { CurrentCharacterId = Document.CurrentCharacterId });
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            if (Fail) throw new InvalidOperationException("Write failed");
            Document = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
