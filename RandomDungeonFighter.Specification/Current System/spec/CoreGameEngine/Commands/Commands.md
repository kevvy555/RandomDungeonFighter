# Commands

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The `CoreGameEngine.Commands` namespace implements a **type-dispatched command pattern** for all mutating gameplay operations. Commands are plain immutable records; `CommandDispatcher` routes them to registered handler functions; results are returned as typed records implementing `ICommandResult`. This separates intent (command) from execution (handler) and from state (models), making operations testable and auditable.

## Components

### ICommand / ICommandResult

Marker interfaces. No members — used purely for type constraints on `CommandDispatcher`.

```csharp
public interface ICommand { }
public interface ICommandResult { }
```

---

### CommandDispatcher

The central router. Maintains a dictionary of handler functions keyed by command `Type`. Handlers are registered at startup (typically in a composition root).

```csharp
public sealed class CommandDispatcher
{
    // Registration
    public void Register<TCommand>(Func<TCommand, ICommandResult> handler)
        where TCommand : ICommand;

    // Typed dispatch — casts result to TResult
    public TResult Dispatch<TResult>(ICommand command)
        where TResult : ICommandResult;

    // Untyped dispatch — returns base ICommandResult
    public ICommandResult Dispatch(ICommand command);
}
```

**Behaviour:**
- `Register<TCommand>` stores `typeof(TCommand)` → handler in an internal `Dictionary<Type, Func<ICommand, ICommandResult>>`.
- `Dispatch` looks up `command.GetType()`, invokes the handler, and returns the result.
- **Throws `InvalidOperationException`** if no handler is registered for the command type.
- Registration is not thread-safe — all `Register` calls must complete before any `Dispatch` calls.

> Handlers live in `Commands/Handlers/` and are wired up during application startup.

---

### Inventory Commands

**Commands:**

| Record | Parameters | Purpose |
|---|---|---|
| `AddItemToInventoryCommand` | `EntityId CharacterId`, `EntityId ItemId` | Add an item to a character's inventory |
| `RemoveItemFromInventoryCommand` | `EntityId CharacterId`, `EntityId ItemId` | Remove an item by id |
| `StoreItemCommand` | `EntityId CharacterId`, `ItemInstance Item` | Add a fully-constructed item instance |

**Results:**

| Record | Fields | Notes |
|---|---|---|
| `InventoryCommandResult` | `bool Success`, `string? ErrorMessage` | Used for Add + Remove |
| `StoreItemCommandResult` | `bool Success`, `string? ErrorMessage` | Used for StoreItem |

> `ErrorMessage` is `null` on success; contains a human-readable reason on failure.

---

### Equipment Commands

**Commands:**

| Record | Parameters | Purpose |
|---|---|---|
| `EquipItemCommand` | `EntityId CharacterId`, `EntityId ItemId`, `EquipmentSlot Slot` | Equip an item into a specific slot |
| `UnequipItemCommand` | `EntityId CharacterId`, `EquipmentSlot Slot` | Remove the item currently in a slot |

**Result:**

```csharp
record EquipmentCommandResult(
    bool Success,
    string? ErrorMessage,
    EntityId? PreviousItemId) : ICommandResult;
```

- `PreviousItemId` is the id of the item that was displaced when equipping into an occupied slot (or `null` if the slot was empty / on failure).
- Callers should move the displaced item back to inventory.

---

## Handler Wiring

Handlers reside in `Commands/Handlers/`. At application startup the composition root calls `CommandDispatcher.Register` for each command type.

Known handler files (not fully read — inferred from directory structure):

| Handler | Commands Handled |
|---|---|
| `InventoryCommandHandler` | Add, Remove, StoreItem |
| `EquipmentCommandHandler` | Equip, Unequip |

Handlers depend on `CharacterService` (to locate the character's inventory/equipment state) and likely `ItemStorageService` (to resolve item instances by id).

---

## Usage Pattern

```csharp
// Startup (composition root)
_dispatcher.Register<AddItemToInventoryCommand>(cmd =>
    _inventoryHandler.Handle(cmd));
_dispatcher.Register<EquipItemCommand>(cmd =>
    _equipmentHandler.Handle(cmd));

// Call site
var result = _dispatcher.Dispatch<InventoryCommandResult>(
    new AddItemToInventoryCommand(characterId, itemId));

if (!result.Success)
    ShowError(result.ErrorMessage);

// Equip with displaced-item handling
var equipResult = _dispatcher.Dispatch<EquipmentCommandResult>(
    new EquipItemCommand(characterId, itemId, EquipmentSlot.MainHand));

if (equipResult.Success && equipResult.PreviousItemId.HasValue)
    _dispatcher.Dispatch(new AddItemToInventoryCommand(characterId, equipResult.PreviousItemId.Value));
```

---

## Rules & Constraints

- R1: All `Register` calls must complete before any `Dispatch` call — not thread-safe during registration.
- R2: `Dispatch` throws `InvalidOperationException` on unregistered command type — callers must ensure all used commands are registered.
- R3: Commands are immutable records — never mutate a command object.
- R4: `EquipmentCommandResult.PreviousItemId` must be checked after equip — caller is responsible for returning displaced items to inventory.
- R5: `ErrorMessage` is always `null` on success — callers should not display error UI without checking `Success` first.

## Known Gaps

| Gap | Detail |
|---|---|
| No undo/redo support | Commands are fire-and-forget; no command history maintained |
| No async command variants | All handlers are synchronous — could block on I/O |
| Handler registration location | Composition root wiring not found in read files |
| Crafting/Magic commands | No crafting or magic-application commands found — may exist in Items domain or not yet implemented |

## Cross-References

- [CoreGameEngine/Items](../Items/Items.md) — `ItemInstance`, `EquipmentSlot`, inventory model
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — scene controllers call `CommandDispatcher`
- [ServiceLayer](../../ServiceLayer/ServiceLayer.md) — `CharacterService`, `ItemStorageService` used by handlers
- [GameFlow/Inventory](../../GameFlow/Inventory/Inventory.md) — primary UI consumer of Inventory + Equipment commands
