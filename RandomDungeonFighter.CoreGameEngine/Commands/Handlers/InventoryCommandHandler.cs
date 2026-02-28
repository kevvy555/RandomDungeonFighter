using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Commands.Handlers;

/// <summary>
/// Handles inventory-related commands by delegating to the <see cref="Inventory"/> aggregate
/// on the resolved <see cref="Character"/>.
/// </summary>
public sealed class InventoryCommandHandler
{
    private readonly Func<EntityId, Character?> _resolveCharacter;
    private readonly ItemStorageService _itemStorage;

    public InventoryCommandHandler(Func<EntityId, Character?> resolveCharacter, ItemStorageService itemStorage)
    {
        _resolveCharacter = resolveCharacter;
        _itemStorage = itemStorage;
    }

    public InventoryCommandResult HandleAdd(AddItemToInventoryCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new InventoryCommandResult(false, "Character not found.");

        var result = character.Inventory.Add(cmd.ItemId);
        return new InventoryCommandResult(result.Success, result.Success ? null : $"Add failed: {result.Status}");
    }

    public InventoryCommandResult HandleRemove(RemoveItemFromInventoryCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new InventoryCommandResult(false, "Character not found.");

        var result = character.Inventory.Remove(cmd.ItemId);
        return new InventoryCommandResult(result.Success, result.Success ? null : $"Remove failed: {result.Status}");
    }

    public StoreItemCommandResult HandleStore(StoreItemCommand cmd)
    {
        _itemStorage.StoreItem(cmd.Item);

        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new StoreItemCommandResult(false, "Item stored but character not found.");

        cmd.Item.OwnerCharacterId = character.Id;
        var addResult = character.Inventory.Add(cmd.Item.ItemId);
        if (!addResult.Success)
            return new StoreItemCommandResult(false, $"Item stored but inventory add failed: {addResult.Status}");

        return new StoreItemCommandResult(true, null);
    }
}
