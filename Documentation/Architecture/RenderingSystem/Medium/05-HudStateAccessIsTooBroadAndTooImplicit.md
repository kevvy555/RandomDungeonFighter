# HUD State Access Is Too Broad And Too Implicit

## Summary

`DungeonHudController` receives a large callback bundle from scene bootstrap rather than a compact typed facade. The controller can reach deeply into gameplay state through lambdas that are hard to track and harder to test.

## Current implementation shape

- Bootstrap passes a broad mix of value getters, texture loaders, inventory actions, and debug-state callbacks into the HUD constructor.
- Dependency discovery requires reading the bootstrap site rather than the HUD type alone.
- UI state refresh and gameplay command wiring are mixed in one constructor surface.

## Why this matters

- Hidden dependencies increase refactor cost.
- The HUD controller becomes harder to test in isolation.
- It is difficult to identify which queries are read-only and which delegates mutate state.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonHudController.cs` - owns the oversized callback surface.
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs` - constructs the callback bundle.
- `RandomDungeonFighter.GraphicsEngine/UI/ResusableControls/InventoryPopupPanel.cs` - part of the HUD tree that depends on controller-fed state.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/CompactCombatConditionPanel.cs` - another HUD consumer that would benefit from typed state.

## Target state

- A `HudStateFacade` or similar typed boundary exposes the read models and commands the HUD actually needs.
- The constructor surface becomes explicit and smaller.

## Implementation outline

1. Inventory the HUD's read-only queries separately from its commands.
2. Define one or more typed interfaces for those responsibilities.
3. Replace lambda injection in bootstrap with facade instances.
4. Move any unrelated responsibilities out of `DungeonHudController` if the constructor is still too broad.

## Validation focus

- Verify inventory actions, HUD refresh, debug panels, and compact condition panels still update correctly.
- Add tests around the facade contract instead of around raw scene lambdas.