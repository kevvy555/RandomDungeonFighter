# Rendering Architecture Audit

The rendering system is understandable once traced from `DungeonGameScene` to `DungeonRenderCoordinator`, but responsibility is not centered in a small number of pure renderer abstractions. Rendering policy is split between the scene, coordinator, tile renderer, handlers, effect controllers, and a separate screen-space UI path.

## Detailed finding packages

- [High/README.md](High/README.md)
- [Medium/README.md](Medium/README.md)
- [Low/README.md](Low/README.md)

## High severity findings

### 1. Legacy creature renderer duplication

- `CharacterBodyRenderer` is explicitly obsolete but still wired through `DungeonTileRenderer.SetTextures()` and `MonsterRenderer.EnsureSpeciesLoaded()`.
- `CreatureLimbRenderer` already handles articulated limbs, pose application, held items, debug rendering, and wound lines.
- This duplicates species loading, body-layout concepts, and draw policy.
- Consolidate to a single articulated creature renderer and retain only corpse-specific helpers if they are still needed.

### 2. Duplicated world composition between standard and contour paths

- `DungeonRenderCoordinator.DrawBasicTilePath()` and `DrawContourMaskPath()` both own floor and wall loops, floor holes, door drawing, player and monster sequencing, and debug overlays.
- Every draw-order change must be mirrored in both branches.
- This is a DRY failure and makes regressions likely whenever world pass ordering changes.
- Consolidate into reusable passes such as background, world objects, creatures, doors, and overlays, then let the contour path wrap only the passes that require stencil state.

### 3. `SpaceRenderer` snapshots mutable world state

- Most renderers read live tile size and world state through delegates or the session controller.
- `SpaceRenderer` stores readonly `_tileSize` and `_world` from first initialization even though zoom changes later in `DungeonInputController.ProcessCameraAndZoom()` and world swaps happen in `DungeonGameScene.SyncWorld()`.
- This breaks consistency with the rest of the render stack and can make space rendering stale after zoom or world replacement.
- Consolidate by passing `Func<float>` and reading `GameSessionController.World` on demand, or recreate the renderer whenever those dependencies change.

### 4. Rendering-adjacent controllers execute gameplay decisions

- `CreatureConditionEffectsController.TickPlayerBleed()` handles save and game-over navigation, not just rendering-related state.
- `DoorInteractionHandler` both draws doors and opens, closes, unlocks, attacks, and plays sounds.
- `ItemPickupHandler` both delegates floor-drop drawing and mutates pickup and inventory state.
- These are SRP violations and boundary leaks between presentation and gameplay mutation.
- Consolidate into pure renderers plus separate orchestration services for interaction and game-state mutation.

## Medium severity findings

### 5. HUD state access is too broad and too implicit

- `DungeonHudController` receives a large callback surface from scene bootstrap instead of a small typed facade.
- Many dependencies are hidden inside lambdas, which makes the controller hard to test and hard to refactor.
- Consolidate behind a dedicated HUD query and command interface.

### 6. Render-batch ownership is fragmented

- `DungeonRenderCoordinator`, `FloorDropRenderer`, `BloodPoolManager`, `CreatureDripManager`, `SpaceRenderer`, `DoorInteractionHandler`, and `TextureLimbDrawStrategy` all restart batches or switch materials.
- Each subsystem assumes knowledge of the caller's batch state.
- This weakens encapsulation and makes draw order and GPU state transitions hard to reason about.
- Consolidate around explicit pass boundaries or a render-command queue.

### 7. `DungeonTileRenderer` is a world compositor, not only a tile renderer

- In addition to environment tiles, it draws player sprites, remote players, monsters, corpses, blood pools, drip particles, and floor drops.
- The name understates the class's responsibility and hides architectural coupling.
- Split environment composition from creature composition and drop sequencing, or rename the class to reflect its actual role.

### 8. Item and floor-drop rendering is split across multiple passes

- Chunks and dropped limbs are drawn before creatures in `DungeonRenderCoordinator.DrawBasicTilePath()`.
- Dropped parts and weapons are drawn later inside `DungeonTileRenderer.DrawMonsters()`.
- The result is that floor-drop rendering policy is distributed across coordinator, tile renderer, pickup handler, and floor-drop renderer.
- Consolidate into one floor-object pass with explicit depth and layering rules.

### 9. `MonsterRenderer` is both renderer and runtime cache manager

- It owns per-species body renderers, per-species limb renderers, dead sprites, per-monster animation controllers, weapon tracking, and anchor caches.
- This mixes rendering with lifecycle and cache invalidation concerns.
- Consolidate per-monster runtime state into a dedicated monster-render runtime or component store.

### 10. Debug and interaction overlays are not a single pass

- `DebugOverlayRenderer` calls appear in standard, contour, and layer-debug branches separately.
- `MiningSwingHandler.DrawRaycastDebug()` and door highlighting are additional overlay paths outside a unified debug pass.
- Consolidate late overlays into a single debug and interaction phase executed after the world pass.

## Low severity findings

### 11. Asset loading and procedural texture creation are repeated in multiple systems

- `BloodPoolManager`, `MonsterRenderer`, `FloorDropRenderer`, and other renderers each create special-purpose textures or manage their own loading and caching rules.
- A shared graphics asset registry or factory would reduce duplicated texture setup and error-handling patterns.

### 12. Direct-render outliers exist outside the dungeon runtime

- Scenes such as `PartAuthoringScene` create their own `Renderer` subclasses and direct `SpriteBatch` rules.
- This is not necessarily wrong, but it bypasses the conventions formed around `DungeonRenderCoordinator` and makes the broader GraphicsEngine render style inconsistent.

## Consolidation map

- Create a `WorldPassGraph` or equivalent render-pass abstraction so standard, contour, and debug paths reuse the same ordered passes.
- Collapse `CharacterBodyRenderer` into the articulated `CreatureLimbRenderer` pipeline and keep a dedicated corpse drawer if needed.
- Introduce an `EffectsRenderer` that owns blood pools, drip particles, severed limbs, hit bursts, floating text, and late overlay ordering.
- Split `DoorInteractionHandler` and `ItemPickupHandler` into pure renderers plus pure interaction services.
- Replace the HUD callback bundle with a typed `HudStateFacade` that exposes read models and commands explicitly.