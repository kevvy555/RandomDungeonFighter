using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Commands.Handlers;

/// <summary>
/// Handles container-based inventory commands by resolving the character,
/// finding the best container via <see cref="ContainerService"/>, and
/// storing/removing items through <see cref="ItemStorageService"/>.
/// </summary>
public sealed class InventoryCommandHandler
{
    private readonly Func<EntityId, Character?> _resolveCharacter;
    private readonly ItemStorageService _itemStorage;
    private readonly ContainerService _containerService;

    public InventoryCommandHandler(
        Func<EntityId, Character?> resolveCharacter,
        ItemStorageService itemStorage,
        ContainerService containerService)
    {
        _resolveCharacter = resolveCharacter;
        _itemStorage = itemStorage;
        _containerService = containerService;
    }

    public InventoryCommandResult HandleAdd(AddItemToContainerCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new InventoryCommandResult(false, "Character not found.");

        var item = _itemStorage.GetItem(cmd.ItemId);
        if (item == null)
            return new InventoryCommandResult(false, "Item not found in storage.");

        if(item.OwnerCharacterId is { } owner&&owner!=character.Id||
            character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId)))
            return new InventoryCommandResult(false,"Item must be owned or unequipped before storing.");
        if (!_containerService.TryStoreInCarriedCompartment(character,item))
            return new InventoryCommandResult(false, "No container has enough volume and weight capacity.");

        while(character.TryReleaseItem(item.ItemId)) { }
        item.OwnerCharacterId=character.Id;
        character.AddOwnedItem(item.ItemId);
        _itemStorage.StoreItem(item);
        return new InventoryCommandResult(true, null);
    }

    public InventoryCommandResult HandleRemove(RemoveItemFromContainerCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new InventoryCommandResult(false, "Character not found.");

        if (_itemStorage.GetItem(cmd.ItemId) is not { } item ||
            item.Parts.Values.Any(p=>p.Compartment is { Contents.Count: > 0 }) ||
            !_containerService.TryDetachFromCarriedCompartment(character,item))
            return new InventoryCommandResult(false, "Item not found in any carried container.");

        character.RemoveOwnedItem(cmd.ItemId);
        _itemStorage.RemoveItem(cmd.ItemId);
        return new InventoryCommandResult(true,null);
    }

    public StoreItemCommandResult HandleStore(StoreItemCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
        {
            _itemStorage.StoreItem(cmd.Item);
            return new StoreItemCommandResult(false, "Item stored but character not found.");
        }

        cmd.Item.OwnerCharacterId = character.Id;
        character.AddOwnedItem(cmd.Item.ItemId);
        var stored=_containerService.TryStoreInCarriedCompartment(character,cmd.Item);
        _itemStorage.StoreItem(cmd.Item);
        return stored?new StoreItemCommandResult(true,null):
            new StoreItemCommandResult(false,"Item stored but no container has sufficient capacity.");
    }


}
