# Item Pickup Refactor Implementation Review

Date: 2026-05-19

## Scope

Review of the implemented pickup-system refactor against the issues documented in:

- [Item Pickup System Deep Dive](../Analysis/Item%20Pickup%20System%20Deep%20Dive/README.md)
- [ArchitectureFindings](../Analysis/Item%20Pickup%20System%20Deep%20Dive/ArchitectureFindings.md)

Primary files reviewed:

- [RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs)
- [RandomDungeonFighter.CoreGameEngine/Services/World/WorldItemPickupService.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/WorldItemPickupService.cs)
- [RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/WorldPickupCoordinator.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/WorldPickupCoordinator.cs)
- [RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/CorpseLootPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/CorpseLootPickupTarget.cs)
- [RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/DroppedWeaponPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/DroppedWeaponPickupTarget.cs)
- [RandomDungeonFighter.GraphicsEngine/Services/HeldBodyPartDisplayMapper.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/HeldBodyPartDisplayMapper.cs)
- [RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs](../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs)
- [RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs)

## Overall Verdict

The refactor is a meaningful improvement, but it does not fully close the pickup-system issues yet.

What improved:

- DD-12 item acquisition is now centralized in [WorldItemPickupService](../../../RandomDungeonFighter.CoreGameEngine/Services/World/WorldItemPickupService.cs).
- Floor-drop rendering and texture-cache ownership were moved out of [ItemPickupHandler](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs) into [FloorDropRenderer](../../../RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs).
- Handler-private severed-limb inventory state was removed and replaced with Core-owned held body parts on [CreatureEntity](../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs).

What remains open:

- one live corpse-loot correctness bug
- one dropped-weapon cleanup regression
- one architectural gap where the intended single pickup entry point still is not the runtime entry point

## Findings

### 1. High — Corpse Resource Loot Can Be Lost On Pickup Failure

Relevant code:

- [CorpseLootPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/CorpseLootPickupTarget.cs#L47)
- [CorpseLootPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/CorpseLootPickupTarget.cs#L51)
- [CorpseLootPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/CorpseLootPickupTarget.cs#L55)

Issue:

- The corpse-loot path calls `AddResourceChunkToCurrentCharacter(chunk)` but ignores the returned success value.
- After that, it always clears the corpse chunks with `corpse.ClearResourceChunks()`.

Impact:

- If resource pickup fails, the world state is still removed.
- This can silently destroy corpse-carried resources.

Why this still matters even after the refactor:

- The old goal was to reduce handler-side duplication and make pickup behavior authoritative in Core.
- This path is now more centralized, but it still has a correctness hole in the new Core-side target implementation.

Recommended fix:

- Treat `AddResourceChunkToCurrentCharacter` the same way [ResourceChunkPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/ResourceChunkPickupTarget.cs#L30) treats it.
- Only clear corpse resource chunks after every transfer has succeeded.

### 2. Medium — Dropped Weapon Texture Cleanup Can Dispose The Wrong Cache Entry

Relevant code:

- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L180)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L184)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L204)
- [DroppedWeaponPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/DroppedWeaponPickupTarget.cs#L14)
- [DroppedWeaponPickupTarget.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/DroppedWeaponPickupTarget.cs#L31)

Issue:

- `ItemPickupHandler` pre-scans forward through dropped weapons to find a `textureItemId` for cleanup.
- `DroppedWeaponPickupTarget` performs the actual pickup by scanning backward and removing the last matching item in range.

Impact:

- When multiple dropped weapons are within the click radius, the handler can dispose the wrong cached texture.
- The removed weapon can keep its stale texture cached, while another item's cache entry gets removed unnecessarily.

Recommended fix:

- Return the picked `ItemId` as part of the pickup result, or perform cache cleanup in the same code path that removes the world item.
- Do not rely on a separate pre-scan with a different traversal order.

### 3. Medium — The New Coordinator Is Not The Actual Runtime Pickup Entry Point

Relevant code:

- [WorldPickupCoordinator.cs](../../../RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/WorldPickupCoordinator.cs#L24)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L197)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L198)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L199)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L200)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L201)
- [DungeonInteractionController.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs#L202)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L171)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L200)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L218)
- [ItemPickupHandler.cs](../../../RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs#L305)

Issue:

- `WorldPickupCoordinator.TryPickupAt(...)` exists, but the runtime still hardcodes pickup order in `DungeonInteractionController`.
- `ItemPickupHandler` then calls individual coordinator methods instead of routing everything through the single coordinator entry point.

Impact:

- The refactor reduced duplication, but the system still has split orchestration.
- Pickup priority still lives in more than one place.
- The code still does not have one definitive runtime pickup entry path.

Recommended fix:

- Route world pickup through `WorldPickupCoordinator.TryPickupAt(...)` from a single call site.
- Keep handler-specific special cases only where they are genuinely outside the coordinator model.

## What The Refactor Successfully Solved

These issues are materially improved:

- The DD-12 container-first, hand-second rule is no longer duplicated across multiple item-like pickup branches.
- `ItemPickupHandler` is slimmer because floor-drop rendering has been extracted.
- Held severed body parts are no longer stored in a handler-private list and are now attached to the character runtime model.

These are real improvements and reduce several of the original architecture problems.

## Validation Performed

- No compile errors were reported for the touched Core and GraphicsEngine projects during review.
- Focused tests passed:
  - [WorldItemPickupServiceTest.cs](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Services/World/WorldItemPickupServiceTest.cs)
  - [HeldBodyPartPickupTest.cs](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Services/World/HeldBodyPartPickupTest.cs)
  - [FloorDropRendererTest.cs](../../../RandomDungeonFighter.GraphicsEngine.Tests/Services/Rendering/FloorDropRendererTest.cs)

Coverage gap noted during review:

- There is no focused test covering corpse resource pickup failure and ensuring corpse resource chunks are preserved on failure.
- There is no focused test covering overlapping dropped weapons and texture-cache cleanup consistency.

## Recommended Next Steps

1. Fix corpse resource transfer so failure does not clear world state.
2. Unify dropped-weapon removal and texture-cache cleanup in one code path.
3. Switch the runtime to use `WorldPickupCoordinator.TryPickupAt(...)` as the actual world pickup entry point.
4. Add targeted tests for the two open regressions above.