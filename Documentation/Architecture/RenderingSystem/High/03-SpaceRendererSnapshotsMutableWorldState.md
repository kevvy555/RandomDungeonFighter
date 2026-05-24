# SpaceRenderer Snapshots Mutable World State

## Summary

`SpaceRenderer` stores `_tileSize` and `_world` at construction time even though zoom and current world references are mutable during gameplay. That makes the space path inconsistent with the rest of the render stack, which generally reads live state through delegates or the session controller.

## Current implementation shape

- `DungeonGameScene.Bootstrap.InitCoreResources()` creates `SpaceRenderer` once.
- The renderer stores readonly tile size and world references in its constructor.
- `DungeonInputController.ProcessCameraAndZoom()` can mutate `DungeonRenderCoordinator.TileSize` later.
- `DungeonGameScene.SyncWorld()` updates the scene's `_world` reference as the session world changes.

## Why this matters

- Space rendering can drift from the actual runtime zoom level.
- Space rendering can keep using a stale world reference after world replacement.
- The inconsistency makes the space path harder to reason about than the rest of the render stack.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/SpaceRenderer.cs` - stores mutable dependencies as constructor snapshots.
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs` - creates and wires the renderer only once.
- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs` - mutates runtime tile size after renderer creation.
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs` - refreshes world references during gameplay.
- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs` - routes into the space path and assumes live state.

## Target state

- `SpaceRenderer` reads live tile size and world state on demand.
- Constructor dependencies are limited to stable services or delegates.
- Space mode follows the same dependency style as the rest of the render stack.

## Implementation outline

1. Replace cached `_tileSize` with `Func<float>` or a coordinator-provided query.
2. Replace cached `_world` with `GameSessionController.World` reads or a `Func<SegmentWorld>`.
3. Update bootstrap wiring to pass the new live dependency accessors.
4. Add focused tests around zoom-sensitive and world-sensitive space rendering math.

## Validation focus

- Verify zoom changes affect the space path immediately.
- Verify world replacement and segment changes do not leave the space path stale.
- Verify departure transition visuals still scale correctly after the dependency change.