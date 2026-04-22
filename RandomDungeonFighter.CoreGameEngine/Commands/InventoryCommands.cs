using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Commands;

/// <summary>
/// Adds an item to a container. The container is resolved from the character's
/// carried/worn items by <see cref="ContainerService.FindBestContainer"/>.
/// </summary>
public sealed record AddItemToContainerCommand(EntityId CharacterId, EntityId ItemId) : ICommand;

/// <summary>
/// Removes an item from the container it currently resides in.
/// </summary>
public sealed record RemoveItemFromContainerCommand(EntityId CharacterId, EntityId ItemId) : ICommand;

/// <summary>
/// Stores a newly created item in <see cref="Services.ItemStorageService"/> and places it
/// into the best available container on the character.
/// </summary>
public sealed record StoreItemCommand(EntityId CharacterId, ItemInstance Item) : ICommand;

public sealed record InventoryCommandResult(bool Success, string? Error) : ICommandResult;

public sealed record StoreItemCommandResult(bool Success, string? Error) : ICommandResult;
