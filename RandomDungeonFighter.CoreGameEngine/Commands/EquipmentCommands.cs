using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Commands;

/// <summary>
/// Equip an item onto a specific body part.
/// <para>
/// <paramref name="BodyPartComponentId"/> targets the <see cref="Physical.Components.BodyPartComponent.ComponentId"/>
/// on the creature. When omitted, the handler falls back to hand-based hold.
/// </para>
/// </summary>
public sealed record EquipItemCommand(
    EntityId CharacterId,
    EntityId ItemId,
    Guid? BodyPartComponentId = null,
    EntityId? ItemPartId = null,
    string? MaterialCategory = null,
    IReadOnlyDictionary<EntityId,EntityId>? ComponentMappings = null) : ICommand;

/// <summary>
/// Unequip an item from a specific body part or release a held item.
/// </summary>
public sealed record UnequipItemCommand(
    EntityId CharacterId,
    Guid? BodyPartComponentId = null,
    EntityId? ItemId = null,
    bool WholeItem = false) : ICommand;

public sealed record EquipmentCommandResult(bool Success, string? Error, EntityId? PreviousItemId = null) : ICommandResult;
