# Rendering Adjacent Controllers Execute Gameplay Decisions

## Summary

Several classes that sit beside the render stack are doing both presentation work and gameplay mutation. That makes the rendering boundary porous and complicates testing, reuse, and future refactoring.

## Current implementation shape

- `CreatureConditionEffectsController.TickPlayerBleed()` handles death, save, character clearing, and game-over navigation.
- `DoorInteractionHandler` draws doors while also opening, closing, unlocking, attacking, and playing sounds.
- `ItemPickupHandler` delegates floor-drop drawing while also coordinating pickup mutation and inventory interactions.

## Why this matters

- These classes violate SRP because they are both presenter and gameplay orchestrator.
- Their APIs are harder to reuse in other scenes or render paths.
- Tests for rendering concerns get entangled with save, navigation, or pickup side effects.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/CreatureConditionEffectsController.cs` - combines effect state with death and navigation flow.
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/DoorInteractionHandler.cs` - mixes door draw logic with interactive door state mutation.
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs` - mixes floor rendering delegation with pickup coordination.
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs` - wires these mixed-responsibility classes into the scene.
- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs` - depends on handlers that currently mix rendering and mutation.

## Target state

- Pure renderers only draw.
- Interaction and game-state mutation live in dedicated orchestration services.
- The scene wires renderers and controllers separately instead of combining both roles in one type.

## Implementation outline

1. Split each mixed class into a presentation part and an interaction or orchestration part.
2. Move navigation, save, pickup, unlock, and attack mutations into non-render services.
3. Keep renderers data-driven so they consume already-resolved state.
4. Rewire bootstrap and interaction controllers to use the new service split.

## Validation focus

- Verify no pickup, door, or bleed behavior changes while extracting the renderer-only pieces.
- Verify the new render-only classes can be used without save, sound, or navigation dependencies.