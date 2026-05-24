# Item Drop System Architecture Findings

## Summary

The item drop system is substantially better than the version reviewed in the previous pass.

The core architectural goals are now mostly in place:

- `DungeonWorldDropProvider` owns `WorldDropService` construction and wiring
- persistent floor items, salvage, and body parts are stored as `PlacedObject`
- severed limbs land once, with species and material preserved through the projectile chain
- inventory body-part drops now use the same provider-backed service acquisition as other inventory drops
- the ballistic landing resolver is live in production, not just in tests

This is no longer a broad ownership failure. The remaining concerns are narrower local defects inside a few producer and rendering paths.

Focused validation also passed for the updated integration tests covering the new drop model.

## Finding 0: Critical - Duplicate Severed-Limb Floor Registration (resolved)

On sever, Core previously added a `PlacedObject` via `PlacedObjectSink` while Graphics added a second body part on ballistic landing. That produced two pick-uppable limbs per sever.

**Resolved policy:** severance now injects `SeveredLimbInfo` for VFX only. `WorldDropService.DropBodyPart` runs once on landing with species and material from the projectile chain.

## Resolved policies

| Topic | Current policy |
| --- | --- |
| Planet storage | One `CelestialBodyState` per celestial body, split by `PlacedLocationContext` surface versus dungeon |
| Floor items | `PlacedObject` with `LinkedItemId`; legacy `DroppedItems` save field ignored |
| Drop authority | `DungeonWorldDropProvider` owns `WorldDropService` construction |
| Severed limbs | Landing-only placement with ballistic snapping to walkable tiles |
| Mining salvage | Detached parts become stored `ItemInstance` records and drop via `DropSalvageItem` |
| Normal dungeon pickup | Reads `PlacedObjects`, `ResourceChunks`, and corpses only |

## Diagram: Current System Shape

```mermaid
flowchart LR
    Producers[Inventory combat injury death mining limb landing] --> Provider[DungeonWorldDropProvider or injected WorldDropService]
    Provider --> DropSvc[WorldDropService]
    DropSvc --> Placed[CelestialBodyState.PlacedObjects]
    DropSvc --> Chunks[CelestialBodyState.ResourceChunks]
    Placed --> Pickup[Pickup and rendering]
    Chunks --> Pickup
```

## Finding 1: High - Some Live Producers Still Default Drops To Dungeon Location

`DropActorContext` now has a `Location` field, and renderer plus pickup code both filter floor content by `PlacedLocationContext`. Several Core producers still create the context without setting that field, which means it silently defaults to `Dungeon`.

Affected paths include:

- `MonsterService.ApplyInjuryDropEffectsFromHit`
- `MonsterService` death and corpse item-drop paths
- `CreatureMeleeCombatService` wear-driven scrap-drop paths

Why this matters:

- surface combat is a live mode in `DungeonInteractionController`
- a surface drop written as `PlacedLocationContext.Dungeon` will be filtered out by both `PickupClickResolver` and `FloorDropRenderer`
- the result is a drop that exists in state but is effectively invisible and unpickable in surface mode

This is the highest-severity remaining issue because it turns a valid drop into unreachable floor content.

## Finding 2: Medium - Multi-Part Mining Salvage Reuses One Offset For The Whole Batch

`MiningSwingHandler.SpawnDroppedParts` now correctly routes detached parts through `WorldDropService`, but it computes `offsetContext` once before the loop and then reuses it for every salvage item in the batch.

Impact:

- if multiple parts detach in one mining result, all salvage items land on the same floor position
- the player sees a stack instead of a spread
- that makes the drop result harder to read and may hide how many salvage pieces were generated

This is a local gameplay bug, not an architectural one.

## Finding 3: Medium - Placed Item Rendering Lost The Old Item-Specific Visual Path

`FloorDropRenderer.DrawDroppedWeapons` now delegates to `DrawPlacedObjects`, and `DrawPlacedObjects` renders generic placeholder rectangles using `PlacedObject.DisplayName`.

What changed:

- the old dropped-weapon path loaded item textures and rendered actual item silhouettes
- the new placed-item path does not use `LinkedItemId`, `ItemStorage`, `ItemRenderer`, or the dropped-weapon texture cache

Impact:

- the unification succeeded functionally, but floor-item visuals are now far more generic
- dropped equipment and salvage no longer use the richer per-item render path in normal dungeon play
- the current tests do not cover this regression because `FloorDropRendererTest` only validates depth filtering

If this placeholder rendering is intentional, the documentation should say so explicitly. If not, this is a user-visible regression.

## Current Strengths

The following previously reported problems are no longer present in the normal dungeon flow:

- no duplicate severed-limb floor registration on sever
- no hard-coded `orc` species on landed body parts
- no `unknown` fallback species and material on normal dungeon limb pickup
- no duplicated `WorldDropService` construction rule between the scene and inventory controller
- no normal-play dependency on `MonsterService.DroppedItems`, `DroppedSalvagePartPickupTarget`, or `SceneDroppedLimbPickupTarget`

## Recommended Next Steps

1. Thread `PlacedLocationContext` through the remaining direct `DropActorContext` construction sites in Core.
2. Move the mining salvage offset calculation inside the per-snapshot loop.
3. Decide whether placed items should regain item-specific rendering, then either restore the texture-backed path or document the placeholder policy and test it.

## Practical State Assessment

The system is now close to the intended architecture. The main review conclusion is:

- the drop model itself is unified
- the persistence model is unified
- the remaining work is cleanup around producer correctness and presentation quality