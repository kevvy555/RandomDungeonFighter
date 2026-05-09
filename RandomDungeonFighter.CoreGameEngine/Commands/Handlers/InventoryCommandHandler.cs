using System;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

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

        var container = _containerService.FindBestContainer(character);
        if (container == null)
            return new InventoryCommandResult(false, "No available container found on character.");

        double remaining = container.MaxVolume - container.CurrentVolume;
        if (remaining <= 0)
            return new InventoryCommandResult(false, "Container cannot accept the item (capacity exceeded).");

        container.Contents.Add(cmd.ItemId);
        return new InventoryCommandResult(true, null);
    }

    public InventoryCommandResult HandleRemove(RemoveItemFromContainerCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new InventoryCommandResult(false, "Character not found.");

        // Search all containers on the character for the item
        foreach (var bodyPart in character.BodyParts)
        {
            if (TryRemoveFromHeldOrWorn(bodyPart, cmd.ItemId))
                return new InventoryCommandResult(true, null);
        }

        return new InventoryCommandResult(false, "Item not found in any container on this character.");
    }

    public StoreItemCommandResult HandleStore(StoreItemCommand cmd)
    {
        _itemStorage.StoreItem(cmd.Item);

        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new StoreItemCommandResult(false, "Item stored but character not found.");

        cmd.Item.OwnerCharacterId = character.Id;
        character.AddOwnedItem(cmd.Item.ItemId);

        var container = _containerService.FindBestContainer(character);
        if (container == null)
            return new StoreItemCommandResult(false, "Item stored but no container available on character.");

        container.Contents.Add(cmd.Item.ItemId);
        return new StoreItemCommandResult(true, null);
    }

    /// <summary>
    /// Searches held and worn items on a body part for containers holding the target item,
    /// and removes it from the first matching container.
    /// </summary>
    private bool TryRemoveFromHeldOrWorn(Physical.Components.BodyPartComponent bodyPart, EntityId itemId)
    {
        // Check held item's compartments
        if (bodyPart.HeldItemId is not null)
        {
            if (TryRemoveFromItemCompartments(bodyPart.HeldItemId.Value, itemId))
                return true;
        }

        // Check worn items' compartments
        foreach (var worn in bodyPart.WornItems)
        {
            if (TryRemoveFromItemCompartments(worn.ItemId, itemId))
                return true;
        }

        return false;
    }

    private bool TryRemoveFromItemCompartments(EntityId containerItemId, EntityId targetItemId)
    {
        var containerItem = _itemStorage.GetItem(containerItemId);
        if (containerItem == null)
            return false;

        foreach (var (_, part) in containerItem.Parts)
        {
            if (part.Compartment == null)
                continue;

            if (part.Compartment.Contents.Remove(targetItemId))
            {
                _itemStorage.RemoveItem(targetItemId);
                return true;
            }
        }

        return false;
    }
}
