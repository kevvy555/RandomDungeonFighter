# Core Architecture Refactoring — Phased Plan

> Based on the gap analysis comparing the current codebase against the architecture spec.
> All changes target `RandomDungeonFighter.CoreGameEngine` unless noted otherwise.
> Desktop project is **not modified** per copilot-instructions (unless a build error forces it).

---

## Phase 1+2 — Split WorldObjectBase + Strong IDs ✅ COMPLETE

**Goal:** Separate identity/gameplay data from spatial/rendering concerns; replace bare `Guid` IDs with typed `EntityId`.

### Final State
```
GameEntity (Core — headless)
├── EntityId Id                    ← Strong typed ID
├── Name, ObjectType               ← Identity
├── Health, MaxHealth              ← Gameplay
├── Durability, MaxDurability      ← Gameplay
├── IsDestructible                 ← Gameplay
└── IsActive                       ← Simulation state

WorldObjectBase : GameEntity (Core — spatial objects)
├── X, Y, Z, Rotation, Scale      ← Spatial
├── Width, Height, Depth           ← Spatial
├── CollisionRadius                ← Spatial
└── IsVisible                      ← Presentation (moved here from GameEntity)

Character : GameEntity             ← Pure data model (no spatial, no rendering)
DungeonTile : WorldObjectBase      ← Spatial object (has position + visibility)
```

### What was done
- Created `GameEntity.cs` — lean base with identity + gameplay only
- `WorldObjectBase` inherits `GameEntity`, adds spatial + `IsVisible`
- `Character` inherits `GameEntity` (no `.X`, `.Y`, `.ImageSource`)
- `ImageSource` removed entirely (full-solution search confirmed zero references)
- `IsVisible` moved from `GameEntity` to `WorldObjectBase` (presentation concern, not simulation)
- `GameEntity.Id` is `EntityId` (not bare `Guid`)
- `EntityIdJsonConverter` added for `System.Text.Json` serialization compatibility
- All `Guid` character ID usage migrated to `EntityId` across:
  - `CharacterService`, `CharacterSelectionController`
  - `GameFlowState`, `GameFlowController`
  - `DungeonSession`, `DungeonSessionStore`, `DungeonGenerationController`
  - `MultiplayerLobbyController`
  - Desktop `DungeonGeneration`, `MultiplayerLobby`

### Design Decisions
- **`IsVisible` is presentation, not simulation.** Kept out of `GameEntity` (headless Core). Lives on `WorldObjectBase` for spatial objects that need render visibility.
- **Single `EntityId` for now.** The Items system is built around `EntityId` extensively. Introducing separate `CharacterId`/`ItemId` wrappers would be a large surface-area change. This is noted as a future option — start with `EntityId` now, migrate to domain-specific ID types if cross-domain mixing becomes a real bug source.
- **Future consideration: domain-specific typed IDs.** A single `EntityId` prevents `Guid` vs `Guid` confusion, but still allows mixing a character's ID with an item's ID. If this becomes a bug source, introduce `CharacterId`, `ItemId`, `WorldEntityId` as thin wrappers around `Guid` for compile-time safety. Deferring for now since the Items subsystem is deeply tied to `EntityId`.

---

## Phase 3 — Inventory & Equipment Aggregates ✅ COMPLETE

**Goal:** Replace raw `List<EntityId>` on `Character` with proper aggregate objects that enforce business rules.

### Final State
```
Character : GameEntity
├── Inventory Inventory        ← Aggregate: Add/Remove/Contains, capacity check, result objects
│   ├── List<EntityId> _itemIds (encapsulated)
│   ├── int Capacity
│   ├── InventoryResult Add(EntityId)
│   ├── InventoryResult Remove(EntityId)
│   └── bool Contains(EntityId)
│
└── Equipment Equipment        ← Aggregate: slot-based equip/unequip, result objects
    ├── Dictionary<EquipmentSlot, EntityId> _slots (encapsulated)
    ├── EquipmentResult Equip(EquipmentSlot, EntityId)
    ├── EquipmentResult Unequip(EquipmentSlot)
    └── IReadOnlyList<EntityId> GetAllEquippedIds()

EquipmentSlot: MainHand, OffHand, Head, Chest, Legs, Feet
```

### What was done
- Created `Inventory.cs` — aggregate with `Add`/`Remove`/`Contains`, `InventoryResult` result type, `Capacity` limit, duplicate prevention
- Created `Equipment.cs` — aggregate with `EquipmentSlot` enum (6 slots), `Equip`/`Unequip`, `EquipmentResult` result type with `PreviousItemId`
- Replaced `Character.InventoryItemIds` (`List<EntityId>`) with `Inventory` aggregate property
- Replaced `Character.EquippedItemIds` (`List<EntityId>`) with `Equipment` aggregate property
- Updated `CharacterService.AddItemToInventory` / `RemoveItemFromInventory` to delegate to `Inventory` aggregate
- Updated `CharacterService.GetInventoryItems` to iterate `Inventory.ItemIds`
- Updated `CharacterCreationAndSelection.RefreshInventoryList` to use `character.Inventory.Count`
- No Desktop changes needed (zero references to old properties outside Core + GraphicsEngine)
- Full-solution search confirmed zero remaining references to `InventoryItemIds` / `EquippedItemIds`

### Design Decisions
- **Inventory.Add does not take mass.** Per review feedback, callers don't pass mass — the service/resolver layer handles encumbrance externally. The aggregate enforces duplicate prevention and capacity limits only.
- **Equipment uses a flat slot enum** (`MainHand`/`OffHand`/`Head`/`Chest`/`Legs`/`Feet`) — matches the existing `EquipmentState` record pattern. Armor is not a separate array; individual body slots are used instead.
- **Result objects over booleans.** `InventoryResult` and `EquipmentResult` carry a typed status enum so callers can distinguish "already exists" vs "capacity exceeded" vs "success". This feeds into the Phase 4 command/result pattern.

---

## Phase 4 — Command / Result Pattern ✅ COMPLETE

**Goal:** Replace direct state mutation from UI with a command → dispatcher → result flow so Core logic is testable and UI is a pure client.

### Final State
```
Commands\
├── ICommand.cs                        ← ICommand + ICommandResult interfaces
├── InventoryCommands.cs               ← AddItemToInventoryCommand, RemoveItemFromInventoryCommand,
│                                        StoreItemCommand + result records
├── EquipmentCommands.cs               ← EquipItemCommand, UnequipItemCommand + result record
├── CommandDispatcher.cs               ← Type-based dispatch: Register<TCommand>() / Dispatch<TResult>()
└── Handlers\
    ├── InventoryCommandHandler.cs     ← Handles add/remove/store via Inventory aggregate
    └── EquipmentCommandHandler.cs     ← Handles equip/unequip via Equipment aggregate

CharacterService
├── Dispatcher (public)                ← Exposed for direct command dispatch from UI
├── ResolveCharacter(EntityId)         ← Maps ID → current character (expandable later)
├── AddItemToInventory(EntityId)       ← Backward-compat wrapper → dispatches command internally
├── RemoveItemFromInventory(EntityId)  ← Backward-compat wrapper → dispatches command internally
└── StoreItemForCurrentCharacter(Item) ← Backward-compat wrapper → dispatches command internally

GraphicsEngine Game1.OnItemComplete
└── Dispatches StoreItemCommand directly (no longer calls StoreItemForCurrentCharacter)
```

### What was done
- Created `ICommand` marker interface and `ICommandResult` with `bool Success`, `string? Error`
- Created inventory commands: `AddItemToInventoryCommand`, `RemoveItemFromInventoryCommand`, `StoreItemCommand`
- Created equipment commands: `EquipItemCommand`, `UnequipItemCommand`
- Created `CommandDispatcher` — type-based routing with `Register<TCommand>()` and `Dispatch<TResult>()`
- Created `InventoryCommandHandler` — resolves character by ID, delegates to `Inventory` aggregate, returns typed result
- Created `EquipmentCommandHandler` — resolves character by ID, delegates to `Equipment` aggregate, returns typed result
- `CharacterService` wires handlers in constructor, exposes `Dispatcher` property
- `CharacterService` backward-compat methods (`AddItemToInventory`, `RemoveItemFromInventory`, `StoreItemForCurrentCharacter`) now dispatch commands internally
- GraphicsEngine `Game1.OnItemComplete` dispatches `StoreItemCommand` directly via `_characterService.Dispatcher`
- Full-solution search confirmed zero direct inventory mutation from GraphicsEngine
- Desktop not modified (attack flow unchanged — `TryAttack`/`TryAttackAt` on `GameSessionController` remain as-is)

### Design Decisions
- **Attack commands deferred.** `GameSessionController.TryAttack` is deeply coupled to dungeon tile/layer simulation and called from Desktop `GameScreen` (which per copilot-instructions we don't modify). Attack will be command-ified when `GameScreen` migrates to GraphicsEngine.
- **Character resolution via closure.** Handlers receive a `Func<EntityId, Character?>` resolver instead of a direct `CharacterService` reference, avoiding circular dependencies. Currently resolves to `_currentCharacter` if IDs match; expandable to full lookup later.
- **Backward-compat wrappers kept.** `CharacterService` retains `AddItemToInventory`/`RemoveItemFromInventory`/`StoreItemForCurrentCharacter` as thin wrappers that dispatch internally. Existing callers (Desktop) continue working without changes.
- **No `IGameEvent` lists on results yet.** `ICommandResult` has `Success` + `Error` only. Event sourcing can be added when needed — the infrastructure supports it via result composition.

---

## Phase 5 — Wire Persistence ✅ COMPLETE

**Goal:** Persist crafted items across sessions so inventory survives app restart.

### Final State
```
IItemStore (Core — interface)              ← Mirrors ICharacterStore pattern
├── GetAsync() → ItemsDocument
└── SaveAsync(ItemsDocument)

ItemsDocument (Core — model)               ← Wraps List<ItemDto>
├── List<ItemDto> Items

LocalItemStore : IItemStore (DAL)          ← File-based implementation
└── Delegates to DesktopStorageClient.LoadItemsAsync / SaveItemsAsync

DesktopStorageClient (DAL)                 ← Now stores 3 file types
├── characters.json                        ← Existing
├── items.json                             ← NEW — persisted item DTOs
└── settings.json                          ← Existing

ItemStorageService (Core — service)        ← Now optionally backed by IItemStore
├── ItemStorageService()                   ← Parameterless: in-memory only (Desktop backward compat)
├── ItemStorageService(IItemStore?)        ← With persistence backing
├── LoadAsync()                            ← Loads persisted items on startup
├── StoreItem(item)                        ← Stores + auto-saves to IItemStore
└── RemoveItem(itemId)                     ← Removes + auto-saves to IItemStore

Persistence flow:
  StoreItemCommand → InventoryCommandHandler → ItemStorageService.StoreItem()
    → _items[id] = item  (in-memory)
    → PersistAsync()     (serialize all items → ItemsDocument → IItemStore → items.json)
```

### What was done
- Created `IItemStore` interface in Core (mirrors `ICharacterStore` pattern: `GetAsync`/`SaveAsync` with `ItemsDocument`)
- Created `ItemsDocument` model class wrapping `List<ItemDto>`
- Added `LoadItemsAsync`/`SaveItemsAsync` to `DesktopStorageClient` with thread-safe semaphore + `items.json` file
- Created `LocalItemStore : IItemStore` in DAL (mirrors `LocalCharacterStore`)
- Updated `ItemStorageService` to accept optional `IItemStore` for persistence backing:
  - `LoadAsync()` reads `ItemsDocument` → maps `ItemDto.ToDomain()` → populates in-memory cache
  - `StoreItem()`/`RemoveItem()` auto-persist via fire-and-forget `PersistAsync()` (serializes all items → DTOs → `IItemStore.SaveAsync`)
  - Parameterless constructor preserved for backward compatibility (in-memory only)
- Wired `LocalItemStore` in GraphicsEngine `Game1.cs` with `LoadAsync()` on startup
- Desktop `Game1.cs` not modified (uses parameterless constructor, in-memory only — per copilot-instructions)
- Leveraged existing `DtoMapping_Item.cs` (`ItemInstance.ToDto()` / `ItemDto.ToDomain()`) — no new mapper needed

### Design Decisions
- **Used `IItemStore` pattern instead of `IPersistenceService`.** The existing `IPersistenceService` has a file-path-per-entity API designed for fine-grained persistence. For the current game state, a simple document-level persist (all items in one `items.json`) is simpler, more practical, and follows the proven `ICharacterStore` pattern.
- **Auto-save on mutation.** `StoreItem()` and `RemoveItem()` trigger `PersistAsync()` fire-and-forget. This keeps the API simple — callers don't need to remember to save.
- **Desktop stays in-memory.** Per copilot-instructions, Desktop is not modified. The parameterless `ItemStorageService()` constructor chains to `this(null)` for backward compatibility.

---

## Phase 6 — World Layer (Stretch) ✅ COMPLETE

**Goal:** Separate "simulation entity" (position, movement, collision) from "data model" (stats, inventory) with adapter objects.

> **Design note:** Phase 1 kept `WorldObjectBase` in Core as an intermediate step. Phase 6 introduces the `World` namespace with `CharacterEntity` and `WorldAdapter`, establishing the pattern for all simulation entities.

### Final State
```
World\
├── CharacterEntity.cs              ← Lightweight simulation entity (EntityId + X/Y/CollisionRadius)
└── WorldAdapter.cs                 ← Factory: CreateEntity(characterId, startX, startY)

DungeonWorld
├── Player (CharacterEntity)        ← Replaces raw PlayerX/PlayerY
├── TryMove / MoveWithSlide         ← Operate on Player.X / Player.Y
└── IsWalkable                      ← Uses Player.CollisionRadius

DungeonSession.Create()
└── Creates CharacterEntity via WorldAdapter → passes to DungeonWorld

GameSessionController
└── All reads: World.Player.X / World.Player.Y
└── SetCollisionRadius → World.Player.CollisionRadius
```

### What was done
- Created `CharacterEntity` — sealed class wrapping `EntityId` + spatial state (`X`, `Y`, `CollisionRadius`). Does NOT inherit `WorldObjectBase` — it's a lightweight simulation-only type.
- Created `WorldAdapter` — static factory `CreateEntity(EntityId, float, float)` for constructing `CharacterEntity` from character ID + spawn position.
- Updated `DungeonWorld` — removed `PlayerX`/`PlayerY`/`CollisionRadiusTiles`; added `CharacterEntity Player` property. Constructor now takes `(DungeonDensityMap, CharacterEntity)`. `TryMove`/`MoveWithSlide` operate on `Player.X`/`Player.Y`. `IsWalkable` uses `Player.CollisionRadius`.
- Updated `DungeonSession.Create` — creates `CharacterEntity` via `WorldAdapter.CreateEntity()` before constructing `DungeonWorld`.
- Updated `GameSessionController` — all `World.PlayerX`/`World.PlayerY` → `World.Player.X`/`World.Player.Y`. `SetCollisionRadius` sets `World.Player.CollisionRadius`.
- Updated Desktop `GameScreen` — 5 rendering call sites updated to use `_world.Player.X`/`_world.Player.Y` (required — build would break without this change).

### Design Decisions
- **`CharacterEntity` does not inherit `WorldObjectBase`.** It's a minimal spatial wrapper — no rendering concerns (`IsVisible`, `Scale`, `Rotation`). This keeps the simulation entity lean and separate from the spatial base class used by `DungeonTile`.
- **Collision radius moved to entity.** `CollisionRadiusTiles` (world-level) → `Player.CollisionRadius` (entity-level). This enables future per-entity collision radii for monsters/NPCs.
- **`WorldAdapter` is a static factory for now.** When Characters gain persistent spatial state (e.g., saving position between sessions), this becomes a bidirectional mapper. The factory pattern is extensible without changing callers.
- **Desktop was modified** because removing `PlayerX`/`PlayerY` from `DungeonWorld` caused build errors (allowed per copilot-instructions).

---

## Phase Dependencies

```
Phase 1+2 ──→ Phase 3 ──→ Phase 4 ──→ Phase 5 ──→ Phase 6
 (DONE)       (DONE)       (DONE)      (DONE)      (DONE)
                                                      │
                                                      ▼
                                               Typed IDs (future)
```

- **Phases 1–6** are complete
- **Typed IDs** (separate `CharacterId`/`ItemId`/`WorldEntityId`) — future migration if cross-domain ID mixing becomes a bug source

---

## Risk Assessment

| Phase | Risk | Mitigation |
|-------|------|------------|
| 1 | Desktop `GameScreen` may reference `Character.X/Y` | Search and fix — `DungeonWorld.PlayerX/Y` is used instead, so impact is likely zero |
| 2 | `LocalCharacterStore` JSON serialization may break with `EntityId` vs `Guid` | Add JSON converter for `EntityId`; migration path for existing save files |
| 3 | `CharacterCreationAndSelection` inventory display uses raw list access | Update to new `Inventory` API — already in GraphicsEngine (allowed to modify) |
| 4 | Large surface area change across many scenes | Implement incrementally — start with inventory commands, expand to attack |
| 5 | No existing save files to migrate | Clean slate — just add persistence layer |
| 6 | `DungeonWorld.PlayerX/Y` is deeply embedded in rendering | `CharacterEntity` can expose same properties initially for backward compat |

---

## Suggested Starting Point

**Begin with Phase 1 + Phase 2 together** as a single PR. They're small, foundational, and will immediately surface any hidden coupling between Core models and rendering code. Estimated scope: ~8-10 files modified, 1-2 new files created.
