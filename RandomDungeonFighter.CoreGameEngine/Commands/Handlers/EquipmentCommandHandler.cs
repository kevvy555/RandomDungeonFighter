using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Commands.Handlers;

/// <summary>
/// Handles equipment-related commands by delegating to the <see cref="Equipment"/> aggregate
/// on the resolved <see cref="Character"/>.
/// </summary>
public sealed class EquipmentCommandHandler
{
    private readonly Func<EntityId, Character?> _resolveCharacter;

    public EquipmentCommandHandler(Func<EntityId, Character?> resolveCharacter)
    {
        _resolveCharacter = resolveCharacter;
    }

    public EquipmentCommandResult HandleEquip(EquipItemCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new EquipmentCommandResult(false, "Character not found.");

        var result = character.Equipment.Equip(cmd.Slot, cmd.ItemId);
        return new EquipmentCommandResult(
            result.Success,
            result.Success ? null : $"Equip failed: {result.Status}",
            result.PreviousItemId);
    }

    public EquipmentCommandResult HandleUnequip(UnequipItemCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new EquipmentCommandResult(false, "Character not found.");

        var result = character.Equipment.Unequip(cmd.Slot);
        return new EquipmentCommandResult(
            result.Success,
            result.Success ? null : $"Unequip failed: {result.Status}",
            result.PreviousItemId);
    }
}
