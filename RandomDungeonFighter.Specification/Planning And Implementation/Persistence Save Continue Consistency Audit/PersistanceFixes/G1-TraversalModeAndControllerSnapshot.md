# G1 - Persist Traversal Mode And Controller Snapshot

## Goal

Continue must restore the same traversal context and controller state that existed when Save was pressed, including underground and space traversal.

## Problem Summary

- Player position is persisted, but the active traversal mode is not.
- `ControllerSnapshot` only survives in-memory transitions.
- `GameSessionController` falls back to `InitializeSurfaceMode()` when no restored controller payload exists.
- A save made underground or in space can therefore reload at the same coordinates with the wrong movement, view, or traversal state.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Models/SessionSaveDocument.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/ControllerSnapshot.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs`

## Required Data Model Changes

- Add a persisted controller-state DTO to `SessionSaveDocument`.
- Capture enough data to reconstruct the active traversal mode without re-deriving it from defaults.
- Expected fields:
  - traversal mode or equivalent controller mode enum,
  - current Z slice,
  - local X and Y position within the active map,
  - spherical coordinates or surface coordinates used by the current mode,
  - underground dig-entry context,
  - space velocity and any other runtime fields required to resume space traversal safely.

## Implementation Plan

1. Define a controller-state DTO in Core persistence models.
2. Add serializer write logic that captures the active controller state at save time.
3. Add serializer read logic that hydrates the DTO back into `GameSessionController` startup state.
4. Update `GameSessionController` initialization so it prefers restored controller state and only calls `InitializeSurfaceMode()` for older saves with no controller payload.
5. Update `DungeonInputController` or the owning handoff point so the snapshot written to persistence is the same snapshot used for scene transitions.

## Design Constraints

- The persisted payload belongs in Core models, not Graphics-only types.
- Backward compatibility is required. Existing saves without this payload must still load.
- Restoration must happen before the first controller-mode-dependent initialization branch runs.

## Acceptance Criteria

- Saving underground and using Continue restores underground traversal without snapping back to surface mode.
- Saving in space restores space traversal and velocity-relevant state.
- Saving on the surface still restores correctly.
- Loading an older save with no controller payload still succeeds and falls back to the current default initialization path.

## Validation

- Add an integration test that saves in at least surface and underground contexts, reloads, and verifies the restored controller mode.
- Add a focused test for backward compatibility where the controller-state payload is absent.