# Item Pickup Refactor

Implementation tracking for the [Item Pickup System Deep Dive](../Analysis/Item%20Pickup%20System%20Deep%20Dive/README.md).

## Phase 1 — Core DD-12 policy (complete)

- Added [`WorldItemPickupService`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/WorldItemPickupService.cs) as the single DD-12 authority (container, then hand, then no space).
- Extended [`PickupResult`](../../../RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/PickupResult.cs) with `RemoveFromWorld` and additional factory methods.
- Removed unused [`PlacedPickupService`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/PlacedPickupService.cs) (replaced, not kept as legacy).
- [`ItemPickupHandler`](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs) delegates item-like pickup to Core.
- Tests: [`WorldItemPickupServiceTest`](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Services/World/WorldItemPickupServiceTest.cs).

## Phase 2 — Limbs and pickup targets (complete)

- Runtime [`HeldBodyPart`](../../../RandomDungeonFighter.CoreGameEngine/Physical/HeldBodyPart.cs) list on [`CreatureEntity`](../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs).
- [`CharacterService`](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs): `GetHeldBodyPartsForCurrentCharacter`, `TryDropHeldBodyPartAt`.
- Removed handler-private `_pickedUpLimbs`; UI reads via [`HeldBodyPartDisplayMapper`](../../../RandomDungeonFighter.GraphicsEngine/Services/HeldBodyPartDisplayMapper.cs).
- Core pickup targets under [`Services/World/Pickup/`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/) and [`WorldPickupCoordinator`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/WorldPickupCoordinator.cs).
- Tests: [`HeldBodyPartPickupTest`](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Services/World/HeldBodyPartPickupTest.cs).

### Deferred

- Persist `HeldBodyPart` in `CharacterDto` (follow-up).
- Converge all scene drop lists into Core-only stores (follow-up).

## Phase 3 — Rendering split (complete)

- [`FloorDropRenderer`](../../../RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs) owns floor draw paths and texture caches.
- [`ItemPickupHandler`](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs) forwards draw calls; pickup logic remains in the handler.
- Tests: [`FloorDropRendererTest`](../../../RandomDungeonFighter.GraphicsEngine.Tests/Services/Rendering/FloorDropRendererTest.cs).

## Review

- [ImplementationReview](./ImplementationReview.md)

## Behavior notes

- `TryPickupPlacedObject` now returns `false` when acquisition fails (fixes prior always-`true` no-space case).
- Salvage parts without a current character still remove from the world with the "Picked up broken part!" message.

## Click-targeted pickup (post-refactor)

Right-click pickup uses **draw-aligned axis-aligned bounds**, not a generous tile radius.

- Entry: [`ItemPickupHandler.TryPickupAtClick`](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs) via [`DungeonInteractionController`](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs).
- Hit test: [`PickupClickResolver`](../../../RandomDungeonFighter.GraphicsEngine/Services/Rendering/PickupClickResolver.cs) + [`FloorDropPickupBounds`](../../../RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropPickupBounds.cs) (mirrors [`FloorDropRenderer`](../../../RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs)).
- Core primitive: [`LocalTileBounds`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/LocalTileBounds.cs), [`PickupTileBounds`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/PickupTileBounds.cs).
- Overlap policy: **topmost drawable** (reverse draw order: placed item > scene limb > placed body part > chunk > weapon > part > corpse), not family priority.
- Execution: resolved target only, via [`PickupEntityFilter`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/PickupEntityFilter.cs) on [`PickupTileContext`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/PickupTileContext.cs).
- Runtime entry: [`WorldPickupCoordinator.TryPickupAt`](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/WorldPickupCoordinator.cs) (single call from [`ItemPickupHandler.TryPickupAtClick`](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs)).
- Dropped-weapon texture cleanup uses `WorldPickupAttempt.PickedItemId` from the same path that removes the world item.
