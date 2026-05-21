# Direct Render Outliers Exist Outside The Dungeon Runtime

## Summary

The main gameplay world has a recognizable render architecture, but some scenes still create their own `Renderer` subclasses and direct `SpriteBatch` rules. These are not necessarily bugs, but they weaken consistency across GraphicsEngine.

## Current implementation shape

- `DungeonGameScene` uses a custom `DungeonRenderer` and a separate `ScreenSpaceRenderer` path.
- `PartAuthoringScene` defines its own `PartAuthoringRenderer` with custom `SpriteBatch` management.
- Some scene-local controls also perform their own draw behavior with direct batching.

## Why this matters

- Scene-level rendering conventions are less consistent across the project.
- Shared render infrastructure is harder to evolve if special scenes all own their own setup.
- Tooling and gameplay scenes can drift in how they manage render state.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/CraftingWorkshop/PartAuthoringScene.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/CraftingWorkshop/CustomControls/CanvasElement.cs`

## Target state

- Shared renderer conventions exist for scenes that need custom drawing.
- Exceptions are explicit and documented when a scene intentionally diverges.

## Implementation outline

1. Document the minimum renderer conventions that custom scenes should follow.
2. Decide which scene-level custom renderers are acceptable exceptions.
3. Extract reusable helpers for common `SpriteBatch` setup where duplication is real.
4. Keep specialized tooling scenes free to diverge only when the shared runtime architecture would be a poor fit.

## Validation focus

- Verify editor and tooling scenes still render correctly after any shared helper extraction.
- Avoid forcing dungeon-runtime abstractions into scenes that genuinely need a different draw model.