using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Commands;

public sealed record AddItemToInventoryCommand(EntityId CharacterId, EntityId ItemId) : ICommand;

public sealed record RemoveItemFromInventoryCommand(EntityId CharacterId, EntityId ItemId) : ICommand;

public sealed record StoreItemCommand(EntityId CharacterId, ItemInstance Item) : ICommand;

public sealed record InventoryCommandResult(bool Success, string? Error) : ICommandResult;

public sealed record StoreItemCommandResult(bool Success, string? Error) : ICommandResult;
