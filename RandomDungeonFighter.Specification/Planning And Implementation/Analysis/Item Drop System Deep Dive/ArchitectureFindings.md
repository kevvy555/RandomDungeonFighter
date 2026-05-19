# Item Drop System Architecture Findings

## Summary

The drop system is in better shape than the old pickup system because there is a real Core-side `WorldDropService`, but it is still only a partial authority.

The main problem is not that drops are completely ad hoc. The main problem is that the runtime mixes:

- Core-owned dropped item registration
- scene-owned fallback stores
- one-off GraphicsEngine drop families
- duplicated service-construction logic
- incomplete data flow for severed body parts

That creates both architectural drift and a few concrete bugs.

## Diagram: Where The Drop System Splits

```mermaid
flowchart LR
    Producers[Inventory combat monster limb mining] --> Shared{WorldDropService used?}
    Shared -- yes --> CoreStores[MonsterService.DroppedItems\nResourceChunks\nPlacedObjects]
    Shared -- no --> SceneStores[DungeonDropRuntime.DroppedParts\nDungeonDropRuntime.DroppedLimbs]
    CoreStores --> Bridge[Dig-state persistence bridge]
    SceneStores --> Drift[Scene-only lifecycle and pickup adapters]
```

## Finding 1: High - Landed Body Parts Are Written With A Hard-Coded Species

When a severed limb lands and the scene has both `CurrentDigState` and `WorldDropService`, the callback in `DungeonGameScene.Bootstrap` writes the resulting placed body part with `new DefinitionId("orc")`.

Why this is a bug:

- the projectile spawn path already tracks the real species on `SeveredLimbProjectile.SpeciesId`
- the placed world object can therefore be stamped with the wrong species
- downstream UI, rendering, crafting, or material logic that depends on species will read corrupted data

Root cause:

- the landing callback signature only forwards part type, mass, and location
- species identity is lost before the scene decides how to register the landed body part

## Finding 2: High - Fallback Dropped Limbs Lose Species And Material Identity On Pickup

`SceneDroppedLimbPickupTarget` reconstructs a `HeldBodyPart` from `DungeonDropRuntime.DroppedLimbs`, but it fills `SpeciesId` and `PrimaryMaterialId` with `"unknown"`.

Why this is a bug:

- fallback-dropped limbs do not preserve the original source identity
- once the player picks one up, the held body part no longer knows what creature or material it came from
- a later re-drop through `CharacterService.TryDropHeldBodyPartAt` will keep propagating that damaged data

Root cause:

- `DroppedLimb` does not carry species or material metadata
- the fallback limb path is only a render-oriented scene model, not a full gameplay model

## Finding 3: Medium - Inventory Body-Part Drops Fail In States Where Item And Material Drops Still Work

`DropInventoryItemAsync` and `DropInventoryMaterialAsync` both call `GetOrCreateDropService()`. `DropInventoryBodyPartAsync` does not. It reads `_drops.WorldDropService` directly and returns `false` when the service is absent.

Why this is a bug:

- dropping an inventory body part is less reliable than dropping an inventory item or material
- the three inventory drop actions appear equivalent from the UI, but the body-part path has a stricter hidden precondition
- this can fail in early scene states where a lazy service could have been created exactly the same way as the other two actions

## Finding 4: Medium - The Ballistic Placement Hook Exists But Is Unused In Production Wiring

`WorldDropService` supports `DropPlacementMode.BallisticLanding` through an injected ballistic resolver. The live scene creates `WorldDropService` without that resolver, and the severed-limb landing callback explicitly uses `DropPlacementMode.ImmediatePoint`.

Impact:

- the Core API suggests that landed drops can resolve through a terrain-aware ballistic location
- the live dungeon scene does not use that capability
- the abstraction is currently deeper in tests than it is in production

This is not just dead code. It also makes the drop service look more authoritative than it currently is.

## Finding 5: Medium - WorldDropService Is Only A Partial Authority

The following paths bypass `WorldDropService` entirely:

- `MiningSwingHandler.SpawnDroppedParts`, which adds directly to `DungeonDropRuntime.DroppedParts`
- `DungeonGameScene.Bootstrap` fallback limb landing, which adds directly to `DungeonDropRuntime.DroppedLimbs`

Why this matters:

- the drop system still has two parallel models: Core-owned world drops and GraphicsEngine-owned scene drops
- pickup code must know both worlds
- save/restore, rendering, and gameplay rules cannot rely on one owner

## Finding 6: Medium - Drop-Service Construction Is Duplicated Across The Scene And Inventory Controller

The live `WorldDropService` is constructed in two places:

- `DungeonGameScene`, during normal bootstrap wiring
- `DungeonInventoryController.GetOrCreateDropService`, as a lazy fallback

Why this is bad architecture:

- the wiring rule for which sinks are active lives in more than one place
- future changes to constructor arguments or active sinks must be kept in sync manually
- service lifetime is being managed from two different abstractions

The duplication is small, but it is in a critical ownership boundary.

## Finding 7: Medium - Drop State Is Fragmented Across Persistent Core State And Scene-Only Lists

Current drop families live in different stores:

| Drop family | Store | Ownership |
| --- | --- | --- |
| Items and armour scrap | `MonsterService.DroppedItems` | Core runtime service |
| Resource chunks | `CelestialBodyState.ResourceChunks` or fallback list | Core state or scene fallback |
| Body-part placed objects | `CelestialBodyState.PlacedObjects` or fallback list | Core state or scene fallback |
| Detached salvage parts | `DungeonDropRuntime.DroppedParts` | GraphicsEngine scene state |
| Fallback severed limbs | `DungeonDropRuntime.DroppedLimbs` | GraphicsEngine scene state |

Impact:

- rendering, pickup, and persistence logic all need special knowledge of individual families
- not every drop family participates in the same save or restore path
- some drop types are domain objects and some are render-time models with gameplay meaning

## Finding 8: Medium - Fallback Drop Sinks Look Transient And Are Not In The Same Persistence Bridge

`DungeonDropRuntime.FallbackDroppedResourceChunks` and `DungeonDropRuntime.FallbackPlacedObjects` exist for states where no `CurrentDigState` is available. The observed scene-transition persistence path only persists `MonsterService` state back into a dig state when one exists.

Risk:

- fallback world drops are not part of the same transition bridge as `MonsterService.DroppedItems`
- surface or pre-dig drops may therefore have a shorter lifetime than dungeon drops
- even if that is intentional, the lifecycle rule is implicit rather than explicit

This is best described as a data-loss risk until the intended lifetime for fallback drops is clarified.

## Recommended Direction

1. Make `WorldDropService` the only registration path for all persistent world drops, including detached salvage parts and landed body parts.
2. Move the `WorldDropService` construction rule to one owner and inject the instance everywhere else.
3. Extend the severed-limb landing contract so species and material identity survive from projectile spawn to landed world object.
4. Remove the asymmetric inventory body-part drop path by using the same lazy or injected service rule as item and material drops.
5. Decide explicitly whether fallback drops are persistent, then wire them into the same bridge or mark them as intentionally transient.

## Practical Refactor Shape

The lowest-risk refactor path is:

1. Extract a single drop-service factory or scene-owned provider.
2. Route `DropInventoryBodyPartAsync` through that same provider.
3. Upgrade severed-limb landing data to carry species and material identity.
4. Convert `DroppedPart` and fallback `DroppedLimb` registrations into `WorldDropService` calls or adapter-backed Core models.
5. Collapse fallback persistence behavior into one explicit policy.

That would keep the current scene behavior while removing the biggest ownership and data-integrity gaps.