# Item Pickup System Architecture Findings

## Summary

The current item pickup system works, but it is structurally split across too many owners and the actual gameplay policy sits in the GraphicsEngine layer.

The main issue is not a single bug. The issue is that `ItemPickupHandler` has become the integration point for:

- input routing side effects
- pickup radius checks
- world-state mutation
- inventory policy
- item creation for salvage parts
- floating-text UI feedback
- dropped-item texture caching
- severed-limb pseudo-inventory state

That makes it hard to change pickup rules without touching both scene code and Core services.

## Diagram: Duplication and Drift Map

```mermaid
flowchart LR
    Part[TryPickupDroppedPart] --> Policy[Container first\nthen hand\nthen No space]
    Corpse[TryLootCorpse] --> Policy
    Weapon[TryPickupDroppedWeapon] --> Policy
    Placed[TryPickupPlacedObject] --> Policy

    PlacedSvc[PlacedPickupService] -. intended owner .-> Policy
    Result[PickupResult] -. intended result model .-> Policy

    Policy --> Drift[Rule drift risk]
```

## Finding 1: DD-12 Pickup Policy Is Duplicated In The Handler

The same item-like pickup rule appears multiple times in `ItemPickupHandler`:

- try container storage first
- if that fails, try to place the item in a hand
- if that fails, show `No space!`

That logic is repeated in these methods:

- `TryPickupDroppedPart`
- `TryLootCorpse`
- `TryPickupDroppedWeapon`
- `TryPickupPlacedObject`

Why this is bad:

- a pickup rule change requires edits in several methods
- each path owns its own success and failure messages
- the Core abstraction that should own pickup policy is bypassed

Impact:

- high risk of rule drift between pickup families
- difficult to make behavior consistent across items, placed objects, and future pickup sources

## Finding 2: GraphicsEngine Owns Gameplay Rules That Belong In Core

`ItemPickupHandler` is in GraphicsEngine, but it performs gameplay and inventory decisions such as:

- creating a new salvage `ItemInstance` for a detached part
- assigning `OwnerCharacterId`
- deciding when an item is container-stored versus hand-held
- deciding when a pickup fails due to capacity
- removing picked objects from world state

This breaks the repository rule that Core should remain engine-agnostic and own gameplay logic.

Impact:

- scene code becomes the source of truth for gameplay behavior
- Core services cannot be trusted as the single pickup authority
- testing pickup rules becomes harder because the policy is embedded in a GraphicsEngine class

## Finding 3: The Existing Core Pickup Abstraction Is Not The Real Owner

`PlacedPickupService` exists in Core, but it is not the path used by `ItemPickupHandler`.

Mismatch details:

- `TryPickupPlacedObject` says it uses `PlacedPickupService`, but the code performs the storage logic inline.
- `PlacedPickupService` currently looks for an empty hand slot and does not implement the same container-first rule used by the handler.
- `PickupResult` exists and models player-facing failure reasons and success text, but the live pickup path still returns `bool` and emits messages directly from GraphicsEngine.

Impact:

- comments and types suggest one design, but runtime behavior follows another
- the codebase carries a stale abstraction that can mislead future work

## Finding 4: Pickup State Is Fragmented Across Too Many Stores

Pickup targets are spread across several unrelated collections:

| Pickup family | Authoritative store | Pickup method |
| --- | --- | --- |
| Corpse loot | `MonsterService.DeadMonsters` | `TryLootCorpse` |
| Dropped weapons and keys | `MonsterService.DroppedItems` | `TryPickupDroppedWeapon` |
| Resource chunks | `CelestialBodyState.ResourceChunks` | `TryPickupFloorChunk` |
| Placed items | `CelestialBodyState.PlacedObjects` | `TryPickupPlacedObject` |
| Salvage parts | `DungeonDropRuntime.DroppedParts` | `TryPickupDroppedPart` |
| Fallback limbs | `DungeonDropRuntime.DroppedLimbs` | `TryPickupDroppedLimb` |
| Picked limbs | `ItemPickupHandler._pickedUpLimbs` | inventory popup callbacks |

Why this is bad:

- the handler must know every list and mutate each one correctly
- there is no single pickup-target interface or adapter layer
- some stores are persistent Core state, while others are scene-only state

Impact:

- adding a new pickup target family means editing the handler directly
- pickup behavior is difficult to reason about end to end

## Finding 5: Severed Limbs Bypass Normal Inventory Completely

Severed limb pickup does not use `CharacterService`, `ItemStorageService`, or `PlacedPickupService`.

Instead:

- the handler copies the limb into a private `_pickedUpLimbs` list
- `InventoryPopupPanel` reads that list through a callback
- `DungeonInventoryController` drops those limbs by calling back into `ItemPickupHandler`
- `WorldDropService.DropBodyPart` converts the picked limb back into a world `PlacedObject`

Why this is bad:

- the limb inventory is UI-facing runtime state owned by a rendering handler
- it is not modeled as normal character inventory
- it is a second inventory system that only exists for body parts

Impact:

- persistence and gameplay semantics differ from regular items
- body-part pickup is harder to reuse, test, or move out of GraphicsEngine

## Finding 6: ItemPickupHandler Has Too Many Responsibilities

The handler is doing at least five jobs:

1. Draw dropped parts, dropped weapons, dropped limbs, resource chunks, and placed objects.
2. Resolve click hit tests and pickup priority.
3. Execute inventory and world-state mutation.
4. Own dropped weapon texture caches and chunk compositing caches.
5. Own picked severed limb state for the inventory popup.

Impact:

- high coupling between rendering and gameplay mutation
- higher risk when changing any single pickup family
- harder to unit-test because the class depends on many services and mutable lists

## Recommended Direction

1. Move pickup policy into a Core-owned world pickup service that returns a typed result like `PickupResult`.
2. Make `ItemPickupHandler` a thin GraphicsEngine adapter that does click detection and message display only.
3. Normalize pickup targets behind one Core-facing abstraction, or converge more targets into `PlacedObject` plus adapters.
4. Eliminate the handler-private severed limb inventory by modeling body parts as proper Core-owned pickupables.
5. Split rendering concerns out of `ItemPickupHandler` so texture caches and draw code do not live beside gameplay mutation.

## Practical Refactor Shape

The safest path is incremental:

1. Introduce a Core service that accepts a resolved pickup target and current character context.
2. Move the duplicated container-first and hand-fallback policy into that service.
3. Return a structured result containing `Success`, `FailReason`, `Message`, and mutation metadata.
4. Update `ItemPickupHandler` to call the Core service for all item-like targets.
5. Convert severed limbs and salvage parts to the same target model once the common item path is stable.

That preserves the current user-facing behavior while reducing the amount of gameplay logic living in GraphicsEngine.