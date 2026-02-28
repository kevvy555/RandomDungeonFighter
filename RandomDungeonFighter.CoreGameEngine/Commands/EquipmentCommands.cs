using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Commands;

public sealed record EquipItemCommand(EntityId CharacterId, EntityId ItemId, EquipmentSlot Slot) : ICommand;

public sealed record UnequipItemCommand(EntityId CharacterId, EquipmentSlot Slot) : ICommand;

public sealed record EquipmentCommandResult(bool Success, string? Error, EntityId? PreviousItemId = null) : ICommandResult;
