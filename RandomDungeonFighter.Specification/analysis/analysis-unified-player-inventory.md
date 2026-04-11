# Analysis 2 — Unified Player Inventory

## Current State

The player's carried items are scattered across **5 separate storage mechanisms** across two different projects:

| Store | Project | Location | What It Holds | Data Type |
|---|---|---|---|---|
| `Inventory` | Core | `CreatureEntity` | Item entity IDs | `List<EntityId>` |
| `Equipment` | Core | `CreatureEntity` | Equipped slot mappings | `Slot → EntityId` |
| `_resourceChunks` | Core | `CreatureEntity` | Mined/harvested materials | `Dictionary<EntityId, ResourceChunkEntity>` |
| `_pickedUpLimbs` | **GraphicsEngine** | `ItemPickupHandler` | Picked-up body parts | `List<DroppedLimb>` |
| `ItemStorageService` | Core | Service | Actual `ItemInstance` objects | Service lookup by EntityId |

---

## Problems

### 1. Body Parts Live Outside Core

`_pickedUpLimbs` is defined in `ItemPickupHandler`, which is a GraphicsEngine rendering class. This violates the Core/GraphicsEngine boundary:

- Body parts in the player's possession are not persisted — if the game is saved and reloaded, picked-up limbs are lost.
- No other system (crafting, trading, quest tracking) can access them.
- Switching to a different renderer would lose the data entirely.

### 2. No Common Attributes Across Item Types

There is no shared definition of physical properties across holdable objects:

| Type | Weight | Size (W/L/H) | Surface Hardness |
|---|---|---|---|
| `ItemInstance` | Partial (some items have it) | No | No |
| `ResourceChunkEntity` | Yes — via `Mass` (density × volume) | Yes — Width/Height/Depth | Yes — `ChunkSurfaceHardness` |
| `DroppedLimb` (body part) | Via `Mass` field | No | No |

There is no single interface or base type that enforces consistent physical attributes.

### 3. Inventory Is Just an ID List

`Inventory.cs` stores `List<EntityId>` with `Add`, `Remove`, and `Contains`. It has no awareness of what those IDs refer to. To get any properties of an item you must cross-reference `ItemStorageService`. Body parts are not in this list at all.

### 4. UI Already Treats Them as Separate

`InventoryPopupPanel` has separate tabs (Items, Materials, Body Parts) backed by completely different queries with different code paths for each. This means any future tab or filter requires touching multiple disconnected systems.

### 5. No Unified Weight or Carry Capacity

Because there is no shared weight model, it is impossible to implement carry capacity limits, encumbrance, or any weight-based gameplay mechanic without touching every individual storage system.

---

## Proposed Solution

### Step 1 — Define a Core-Level `IInventoryItem` Interface

```csharp
// Core project
public interface IInventoryItem
{
    EntityId Id { get; }
    string DisplayName { get; }
    ItemCategory Category { get; }   // Item, Material, BodyPart, Weapon, etc.
    float Weight { get; }            // kg
    float Width { get; }             // cm
    float Length { get; }            // cm
    float Height { get; }            // cm
    float SurfaceHardness { get; }   // game-scale hardness value
}
```

### Step 2 — Make All Holdable Types Implement It

- **`ItemInstance`** — already has partial weight data; extend to implement the interface
- **`ResourceChunkEntity`** — already has Mass, Width/Height/Depth, ChunkSurfaceHardness; implement the interface as thin wrappers
- **`HeldBodyPart`** — new Core model that wraps severed limb data and implements `IInventoryItem`; replaces `DroppedLimb` in inventory context

### Step 3 — Create a `HeldBodyPart` Core Model

```csharp
// Core project — replaces _pickedUpLimbs in GraphicsEngine
public sealed class HeldBodyPart : IInventoryItem
{
    public EntityId Id { get; init; }
    public BodyPartType PartType { get; init; }
    public string DisplayName => PartType.ToString();
    public ItemCategory Category => ItemCategory.BodyPart;
    public double Mass { get; init; }
    public float Weight => (float)Mass;
    public float Width { get; init; }
    public float Length { get; init; }
    public float Height { get; init; }
    public float SurfaceHardness { get; init; }
}
```

### Step 4 — Unify Storage in `CreatureEntity`

Replace the three separate Core stores with a single unified bag:

```csharp
// Replace:
//   public Inventory Inventory { get; }
//   private Dictionary<EntityId, ResourceChunkEntity> _resourceChunks
//   (and _pickedUpLimbs moves from GraphicsEngine into here)

// With:
private readonly List<IInventoryItem> _inventoryItems = new();
public IReadOnlyList<IInventoryItem> InventoryItems => _inventoryItems;
```

- `Equipment` stays separate — it is a slot system, not a bag, and references items that are also in the unified inventory
- `ItemStorageService` can remain for item resolution but should delegate to the unified inventory for presence checks

### Step 5 — Move `_pickedUpLimbs` Into Core

- `ItemPickupHandler` calls a Core service (e.g., `CharacterService.AddBodyPartToInventory(HeldBodyPart)`) instead of maintaining its own list
- The service adds the `HeldBodyPart` to the unified `_inventoryItems` on the character
- `InventoryPopupPanel` queries the unified inventory with a category filter: `character.InventoryItems.Where(i => i.Category == ItemCategory.BodyPart)`

### Step 6 — Update `InventoryPopupPanel`

All three tabs (Items, Materials, Body Parts) become a single filtered view over the unified list:

```csharp
var items     = character.InventoryItems.Where(i => i.Category == ItemCategory.Item);
var materials = character.InventoryItems.Where(i => i.Category == ItemCategory.Material);
var bodyParts = character.InventoryItems.Where(i => i.Category == ItemCategory.BodyPart);
```

---

## Optional Extensions (Once Unified)

| Feature | Enabled By |
|---|---|
| Carry capacity / encumbrance | `Weight` on all items |
| Item fits in container check | `Width/Length/Height` on all items |
| Material hardness comparison | `SurfaceHardness` on all items |
| Unified sort/filter in UI | Single list with category field |
| Save/load body parts in inventory | Parts now in Core, serialised with character |

---

## Priority

**Medium effort, high architectural value.** The fragmentation causes save/load data loss for body parts today and will block any future inventory feature (crafting from carried parts, trading, encumbrance). The `IInventoryItem` interface is the minimal first step and can be introduced without breaking existing behaviour.
