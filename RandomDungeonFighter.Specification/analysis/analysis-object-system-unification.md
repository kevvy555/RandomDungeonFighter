# Analysis 3 -- Object System Unification

## 1. Scope

This analysis covers every type of physical object that exists in the game world or player inventory, how they are stored, how they move between states (world-floor, corpse-loot, inventory, equipped), and where inconsistencies exist.  The goal is a unified, consistent model that works for:

- **Temporary world objects** (dropped on floor, lightweight)
- **Full-detail objects** (in inventory, equipped, in crafting)
- **Future object types** (furniture, processed materials, quest items, containers)

---

## 2. Current Object Types -- Full Audit

### 2.1 Inheritance Hierarchy (as-built)

```
PhysicalBase (IPhysical)
  |-- GameEntity (Id, Name, Health, Durability, IsActive)
  |     |-- WorldEntity (Position, X/Y/Z, Rotation, Scale, CollisionRadius, IsVisible)
  |     |     |-- CreatureEntity (BodyParts, Inventory, Equipment, ResourceChunks, Blood, Stats)
  |     |     |     |-- Character (HealthRegenPerSecond, CompletedDungeons)
  |     |     |          |-- MonsterInstance (AI, State, Tier, Speed, Pathfinding)
  |     |     |-- ResourceChunkEntity (Purity, Yield, ChunkSurfaceHardness, IDamageable)
  |     |     |-- CorpseEntity (DepthLevel, StackHeight, CarriedItemIds, CarriedChunks, IDamageable)
  |     |     |-- DroppedItemEntity [Core/WorldObjects] (ItemInstance wrapper, IDamageable, full per-part durability)
  |     |     |-- Tile, TileLayer, PlaceholderEntity
  |
  |-- ComponentObject (ComponentId, DefinitionId, Durability, Instability, Transform3D)
        |-- BodyPartComponent (PartType, JointType, Tissues, WoundState, BleedRate)
        |-- ItemPartComponent (MQ, AQ, Transform2D compat)
```

### 2.2 Non-Hierarchy Objects (not in the PhysicalBase tree)

| Type | Location | Inherits | Description |
|------|----------|----------|-------------|
| `ItemInstance` | Core/Items/Instances | (standalone class) | Composite item: parts graph + connections + stress + magic. **No** PhysicalBase, no dimensions, no Mass |
| `DroppedLimb` | **GraphicsEngine**/Scenes | (standalone class) | Severed body part on dungeon floor. Has Mass, WorldX/Y, DepthLevel, Texture, DrawSize. **No** Id, **no** PhysicalBase |
| `DroppedPart` | **GraphicsEngine**/Scenes | (standalone class) | Broken-off weapon part on floor. Has ItemPartComponent + WorldX/Y + Texture. **No** Id |
| `DroppedItemEntity` | Core/Monsters | WorldEntity | Lightweight world-dropped weapon stub. Has ItemId, SourceSpeciesId. **No** full item data -- just an ID reference |
| `SeveredLimbInfo` | Core/Physical | (record struct) | Transient event data: PartType, Mass, DamageDealt. Used to fire severing events |

### 2.3 Storage Mechanisms on CreatureEntity

| Store | Field | Type | What Goes In |
|-------|-------|------|--------------|
| `Inventory` | `Inventory` | `List<EntityId>` | Item IDs (weapons, keys, salvaged parts) |
| `Equipment` | `Equipment` | `Dict<EquipmentSlot, EntityId>` | Equipped item IDs (one per slot) |
| `_resourceChunks` | `ResourceChunks` | `Dict<EntityId, ResourceChunkEntity>` | Mined/harvested resource chunks |
| `_pickedUpLimbs` | (**GraphicsEngine** `ItemPickupHandler`) | `List<DroppedLimb>` | Picked-up severed body parts |

### 2.4 External Storage

| Service | What It Stores | Backing |
|---------|----------------|---------|
| `ItemStorageService` | `ItemInstance` objects (by EntityId) | In-memory + optional `IItemStore` persistence |
| `MonsterService._droppedItems` | `DroppedItemEntity` lightweight refs | In-memory, persisted via `CelestialBodyState` |

---

## 3. Identified Inconsistencies

### 3.1 Body Parts Live Outside Core

**Severity: Critical**

`_pickedUpLimbs` is a `List<DroppedLimb>` in `ItemPickupHandler` (GraphicsEngine). This means:
- Body parts are **not persisted** -- save and reload loses them
- Core systems (crafting, trading, quest checks) **cannot access** them
- `DroppedLimb` has no `EntityId`, no material, no species, no dimensions -- just Mass and PartType
- An engine switch would lose this data entirely

### 3.2 Two Different DroppedItemEntity Classes

**Severity: High**

There are **two unrelated classes** both named `DroppedItemEntity`:
1. `Core/WorldObjects/DroppedItemEntity` -- Full IDamageable entity wrapping an ItemInstance, with per-part durability
2. `Core/Monsters/DroppedItemEntity` -- Lightweight stub with just `ItemId + SourceSpeciesId + X/Y/DepthLevel`

They share a name but have completely different purposes and structures. The Monsters version is what MonsterService uses for floor-dropped weapons. The WorldObjects version exists but is not used by the floor-drop system.

### 3.3 ItemInstance Has No Physical Properties

**Severity: High**

`ItemInstance` does not inherit from `PhysicalBase`. It has:
- No `Width/Height/Depth`
- No `Mass`
- No `Volume`
- No `MaterialId` at the item level

Mass must be computed by summing `ItemPartComponent.Mass` across all parts -- there is no cached aggregate. Weight display in the inventory UI requires calling `IDerivedStatsService.ComputeItem()` which recomputes from parts each time.

### 3.4 DroppedLimb and DroppedPart Are GraphicsEngine-Only

**Severity: High**

Both are defined in `DungeonGameScene.cs` in GraphicsEngine:
- `DroppedLimb`: No EntityId, no MaterialId, no dimensions, no species ID. Just PartType + Mass + rendering data
- `DroppedPart`: Wraps an `ItemPartComponent` + rendering data. No EntityId of its own

These are world objects with gameplay significance (can be picked up) but they live entirely in the rendering layer.

### 3.5 Resource Chunks Are Stored Separately From Items

**Severity: Medium**

`CreatureEntity` has both `Inventory` (item IDs) and `_resourceChunks` (full entity objects). When a resource chunk is added, its ID is also added to `Inventory` via `AddResourceChunk()`. This means:
- `Inventory.ItemIds` contains a mix of item IDs and chunk IDs
- But item lookup via `ItemStorageService.GetItem(id)` returns null for chunk IDs
- Chunk lookup requires `GetResourceChunk(id)` -- a different path
- The UI uses `GetMaterialSummaries()` which aggregates chunks, bypassing Inventory entirely

### 3.6 No Shared Weight/Size Interface Across Holdable Types

**Severity: Medium**

| Type | Has Mass? | Has Dimensions? | Has MaterialId? | Has SurfaceHardness? |
|------|-----------|-----------------|-----------------|---------------------|
| `ItemInstance` | Via parts sum only | No | Per-part only | No |
| `ResourceChunkEntity` | Yes (PhysicalBase) | Yes (W/H/D) | Yes | Yes |
| `DroppedLimb` | Mass field only | No | No | No |
| `BodyPartComponent` | Yes (PhysicalBase) | Yes (W/H/D) | Yes (DefinitionId) | No |
| `ItemPartComponent` | Yes (PhysicalBase) | Yes (W/H/D) | Yes | No |

There is no `IInventoryItem` or `IHoldable` interface.

### 3.7 Inconsistent World-Object Lifecycle

| Object | How Spawned on Floor | How Picked Up | Where Stored After Pickup |
|--------|---------------------|---------------|--------------------------|
| Resource Chunk | Mining produces `ResourceChunkEntity` in `CelestialBodyState.ResourceChunks` | `TryPickupFloorChunk` -> `CharacterService.AddResourceChunkToCurrentCharacter` | `CreatureEntity._resourceChunks` (Core) |
| Severed Limb | Combat severs -> `SeveredLimbInfo` event -> `DungeonGameScene` creates `DroppedLimb` | `TryPickupDroppedLimb` -> added to `_pickedUpLimbs` | `ItemPickupHandler._pickedUpLimbs` (**GraphicsEngine**) |
| Weapon/Key | Monster death -> `MonsterService` creates `DroppedItemEntity` (Monsters) | `TryPickupDroppedWeapon` -> `CharacterService.StoreItemForCurrentCharacter` | `ItemStorageService` + `Inventory` (Core) |
| Broken Weapon Part | Combat -> `DungeonGameScene` creates `DroppedPart` | `TryPickupDroppedPart` -> creates `ItemInstance` wrapper -> `CharacterService.StoreItemForCurrentCharacter` | `ItemStorageService` + `Inventory` (Core) |
| Corpse Loot (items) | Monster death -> IDs transferred to `CorpseEntity.CarriedItemIds` | `TryLootCorpse` -> `CharacterService.StoreItemForCurrentCharacter` | `ItemStorageService` + `Inventory` (Core) |
| Corpse Loot (chunks) | Boss death rewards -> chunks on `CorpseEntity.CarriedChunks` | `TryLootCorpse` -> `CharacterService.AddResourceChunkToCurrentCharacter` | `CreatureEntity._resourceChunks` (Core) |

Three different pickup paths, three different storage targets, two different projects.

### 3.8 No Deferred Detail System

All world objects currently carry full detail. For a world with potentially hundreds of resource chunks on the floor, each `ResourceChunkEntity` inherits the full `WorldEntity` -> `GameEntity` -> `PhysicalBase` chain with SpatialCoordinate, Name, Health, MaxHealth, Durability, etc. There is no lightweight "proxy" for objects where only basic info is needed until interaction.

---

## 4. The Three Object Lifecycle States

Every physical object in the game moves through up to three states:

| State | Description | Needs |
|-------|-------------|-------|
| **World-Floor** | Object exists in the game world (dungeon floor, surface, etc.) | Position, visual representation, interaction hitbox, basic identity. Should be as lightweight as possible |
| **Held/Inventory** | Object is carried by a creature | Full physical properties (weight, size, material), identity, category. Must be in Core |
| **Equipped/Active** | Object is equipped or being used | Full detail + slot binding + derived stats |

Currently, the transition between these states is handled ad-hoc per object type with no shared contract.

---

## 5. Proposed Unified Object System

### 5.1 Design Principles

1. **Single identity contract**: Every object gets an `EntityId` from the moment it exists
2. **Shared physical contract**: All holdable objects implement `IPhysical` (Mass, Volume, Density) plus a new `IWorldObject` for identity + category
3. **Core-only inventory**: All carried objects live in Core, never in GraphicsEngine
4. **Deferred detail where appropriate**: World-floor objects can use a lightweight proxy that upgrades to full detail on pickup
5. **Consistent lifecycle**: All objects follow the same World-Floor -> Held -> Equipped flow via shared services

### 5.2 New Interface: IWorldObject

```csharp
/// <summary>
/// Core contract for any discrete physical object in the game world.
/// All objects that can exist on the floor, in inventory, in containers,
/// or be interacted with implement this.
/// </summary>
public interface IWorldObject
{
    EntityId ObjectId { get; }
    string DisplayName { get; }
    WorldObjectCategory Category { get; }
}

public enum WorldObjectCategory
{
    Item,           // Constructed items (weapons, tools, armour, keys)
    Material,       // Raw/processed resource chunks
    BodyPart,       // Severed body parts
    Furniture,      // Placeable furniture (future)
    QuestItem,      // Special quest objects (future)
    Consumable      // Potions, food, etc. (future)
}
```

### 5.3 New Interface: IHoldable (extends IWorldObject + IPhysical)

```csharp
/// <summary>
/// Contract for any object that can be picked up and carried.
/// Provides the physical properties needed for inventory weight,
/// size checks, crafting, and UI display.
/// </summary>
public interface IHoldable : IWorldObject, IPhysical
{
    DefinitionId PrimaryMaterialId { get; }
    double SurfaceHardness { get; }
    double Width { get; }
    double Height { get; }
    double Depth { get; }
}
```

### 5.4 Updated Type Implementations

#### ResourceChunkEntity (already close -- thin adapter)
Already has Mass, Volume, Density, MaterialId, dimensions, SurfaceHardness. Just needs to implement `IHoldable`:
```
Category = WorldObjectCategory.Material
ObjectId = Id (from GameEntity)
DisplayName = material display name
PrimaryMaterialId = MaterialId
```

#### HeldBodyPart (NEW -- replaces DroppedLimb in inventory)
```csharp
public sealed class HeldBodyPart : PhysicalBase, IHoldable
{
    public EntityId ObjectId { get; init; }
    public string DisplayName => $"Severed {PartType}";
    public WorldObjectCategory Category => WorldObjectCategory.BodyPart;

    public BodyPartType PartType { get; init; }
    public string SpeciesId { get; init; }
    public DefinitionId PrimaryMaterialId { get; init; }  // e.g. mat_flesh
    public double SurfaceHardness { get; init; }

    // Width, Height, Depth, Mass inherited from PhysicalBase
}
```

#### ItemInstance (adapter wrapper, not direct inheritance)
`ItemInstance` should NOT change its fundamental structure (it is a graph of parts, not a single physical object). Instead, we provide an `ItemHoldableAdapter`:
```csharp
/// <summary>
/// Adapts an ItemInstance to IHoldable by computing aggregate physical
/// properties from its parts. Cached/computed lazily.
/// </summary>
public sealed class ItemHoldableAdapter : IHoldable
{
    private readonly ItemInstance _item;
    private readonly IDefinitionStore _defs;

    public EntityId ObjectId => _item.ItemId;
    public string DisplayName => _item.Name;
    public WorldObjectCategory Category => WorldObjectCategory.Item;

    public DefinitionId PrimaryMaterialId => _item.Parts.TryGetValue(_item.RootPartId, out var root) 
        ? root.MaterialId : default;

    public double Mass => _item.Parts.Values.Sum(p => p.Mass);
    public double Volume => _item.Parts.Values.Sum(p => p.Volume);
    public double Density => Volume > 0 ? Mass / Volume : 0;
    public double SurfaceHardness { get; }  // from root part material

    public double Width { get; }   // bounding box of assembled item
    public double Height { get; }
    public double Depth { get; }
}
```

### 5.5 Unified Inventory Storage

Replace the three-store model with a single typed bag:

```
CreatureEntity:
    Inventory (existing)    -> becomes the ID index + capacity/encumbrance
    Equipment (existing)    -> stays as-is (slot bindings)
    _resourceChunks         -> REMOVED (chunks stored via unified system)

    NEW: _heldObjects : Dictionary<EntityId, IHoldable>
```

- `Inventory` remains the ordered ID list with capacity checks
- `_heldObjects` provides the actual object storage, keyed by EntityId
- Resource chunks, body parts, and items all go in `_heldObjects`
- `Equipment` stays separate -- it maps slots to IDs that reference objects in `_heldObjects`
- `ItemStorageService` remains as the persistence layer for `ItemInstance` graphs, but inventory presence is unified

### 5.6 World-Floor Lightweight Proxies

For objects on the dungeon floor, introduce a Core-level `FloorObject`:

```csharp
/// <summary>
/// Lightweight representation of any object on the game world floor.
/// Contains only what is needed for rendering and basic interaction.
/// On pickup, resolves to the full IHoldable detail.
/// </summary>
public sealed class FloorObject
{
    public EntityId ObjectId { get; init; }
    public WorldObjectCategory Category { get; init; }
    public string DisplayName { get; init; }

    // Spatial (world position)
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float WorldZ { get; set; }
    public int DepthLevel { get; set; }
    public int DungeonIndex { get; set; }

    // Minimal physical (for rendering size)
    public double Mass { get; init; }
    public float VisualScale { get; init; } = 1f;

    // Optional deferred detail
    public DefinitionId? MaterialId { get; init; }
    public BodyPartType? PartType { get; init; }      // for body parts
    public string? SpeciesId { get; init; }            // for body parts
    public EntityId? LinkedItemId { get; init; }       // for items (ref to ItemStorageService)

    // State
    public bool IsActive { get; set; } = true;
}
```

This replaces `DroppedLimb`, `DroppedPart`, and the Monsters `DroppedItemEntity` -- all three become a `FloorObject` in Core.

### 5.7 Pickup Flow (Unified)

```
Player right-clicks FloorObject
   |
   v
FloorPickupService.TryPickup(FloorObject)  [Core service]
   |
   |-- Category == Material:
   |     Resolve full ResourceChunkEntity (may already be full, or hydrate from proxy)
   |     Add to creature._heldObjects via IHoldable
   |
   |-- Category == BodyPart:
   |     Create HeldBodyPart from FloorObject fields
   |     Add to creature._heldObjects
   |
   |-- Category == Item:
   |     Resolve ItemInstance from ItemStorageService via LinkedItemId
   |     Wrap in ItemHoldableAdapter
   |     Add to creature._heldObjects
   |
   v
Inventory.Add(objectId)  -- unified ID tracking
GraphicsEngine removes FloorObject from render list
```

---

## 6. Class Diagram -- Current System

See: [diagram-current-object-system.md](./diagrams/diagram-current-object-system.md)

---

## 7. Class Diagram -- Proposed System

See: [diagram-proposed-object-system.md](./diagrams/diagram-proposed-object-system.md)

---

## 8. Key Differences: Current vs Proposed

| Aspect | Current | Proposed |
|--------|---------|----------|
| **Body parts in inventory** | GraphicsEngine `_pickedUpLimbs` (not persisted) | Core `HeldBodyPart` in `HeldObjectStore` (persisted) |
| **Shared physical interface** | None across holdable types | `IHoldable` : `IWorldObject` + `IPhysical` |
| **Floor objects** | 4 different types across 2 projects | Single `FloorObject` in Core |
| **Inventory storage** | 3 separate stores + external service | `HeldObjectStore` (unified dict) + `Inventory` (ID index) |
| **Item physical properties** | Computed on demand from parts via service | `ItemHoldableAdapter` caches aggregates |
| **Pickup flow** | 4 different code paths in GraphicsEngine | Single `FloorPickupService` in Core |
| **Weight/encumbrance** | Impossible to compute uniformly | `IHoldable.Mass` on every carried object |
| **Persistence** | Body parts lost, chunks separate, items separate | All types persisted uniformly via `IHoldable` |
| **DroppedItemEntity conflict** | Two classes with same name | Single `FloorObject` replaces both |

---

## 9. Deferred-Detail Strategy

The user identified that not all world-floor objects need full detail:

| Object Type | On Floor | On Pickup |
|-------------|----------|-----------|
| **Resource Chunk** | **Deferred**: Only need Mass, MaterialId, visual scale. Full Purity/Yield/Hardness can wait | **Full**: Hydrate remaining properties from MaterialId + stored metadata |
| **Body Part** | **Full on floor**: Need Mass, PartType, SpeciesId for identification and crafting value assessment | **Full**: Convert `FloorObject` fields directly to `HeldBodyPart` |
| **Item (weapon/key/etc.)** | **Reference only**: `FloorObject.LinkedItemId` points to `ItemStorageService`. No item data duplicated on floor | **Full**: Resolve from `ItemStorageService`, wrap in `ItemHoldableAdapter` |
| **Furniture (future)** | **Deferred**: Only need visual ID + position | **Full**: Hydrate from furniture definition store |

The `FloorObject` design supports this naturally: it carries only the fields needed for floor rendering and basic identification, with optional fields for category-specific data.

---

## 10. Migration Path

### Phase 1: Interfaces (No breaking changes)
1. Define `IWorldObject` and `IHoldable` interfaces in Core
2. Make `ResourceChunkEntity` implement `IHoldable`
3. Create `HeldBodyPart` in Core implementing `IHoldable`
4. Create `ItemHoldableAdapter` wrapping `ItemInstance` as `IHoldable`

### Phase 2: Unified Storage (Internal refactor)
1. Add `HeldObjectStore` to `CreatureEntity`
2. Move body part pickup from GraphicsEngine to Core
3. Migrate `_resourceChunks` storage to use `HeldObjectStore`
4. Update `CharacterService` pickup methods to go through unified store
5. Update persistence (save/load) to serialize `HeldObjectStore`

### Phase 3: Floor Objects (Replace scattered types)
1. Create `FloorObject` in Core
2. Replace `DroppedLimb`, `DroppedPart`, Monsters `DroppedItemEntity` with `FloorObject`
3. Create `FloorPickupService` in Core
4. Move pickup logic from `ItemPickupHandler` to `FloorPickupService`
5. `ItemPickupHandler` becomes a thin rendering adapter over Core data

### Phase 4: Cleanup
1. Remove duplicate `DroppedItemEntity` in Monsters namespace (or rename to avoid confusion)
2. Remove `_pickedUpLimbs` from `ItemPickupHandler`
3. Remove `_resourceChunks` from `CreatureEntity` (now in `HeldObjectStore`)
4. Update `InventoryPopupPanel` to query unified `HeldObjectStore` with category filters

---

## 11. Questions for Review

| # | Question |
|---|----------|
| 1 | Should `ItemInstance` eventually inherit from `PhysicalBase` directly, or is the adapter pattern preferred to avoid changing the item graph structure? |
| 2 | Should `FloorObject` be an entity (with EntityId and full GameEntity inheritance) or a lightweight POCO as proposed? Entities carry more weight but integrate with the existing entity system |
| 3 | For deferred resource chunks -- should the floor version be a true proxy that lazy-loads, or a separate lightweight struct that gets replaced by a full entity on pickup? |
| 4 | Should `HeldObjectStore` be a new aggregate on `CreatureEntity`, or should it replace `Inventory` entirely (with `Inventory` becoming just the ordering/capacity layer over `HeldObjectStore`)? |
| 5 | Is `WorldObjectCategory` the right enum, or should the existing `ItemCategory` be extended? (`ItemCategory` currently has Material, Item, BodyPart) |
| 6 | Should corpse-carried items transition through `FloorObject` when a corpse is destroyed, or should they go directly into inventory? |
| 7 | For the `ItemHoldableAdapter` -- should aggregate physical properties (bounding box, total mass) be cached eagerly on finalization, or computed lazily each time? |
