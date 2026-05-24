# Render Batch Ownership Is Fragmented

## Summary

Batch and material ownership is spread across many subsystems. Multiple renderers end or restart `SpriteBatch`, and one effect path uses `Batcher` material switching internally. Each subsystem currently assumes knowledge of the caller's active batch state.

## Current implementation shape

- `DungeonRenderCoordinator` opens and closes many render passes directly.
- `FloorDropRenderer`, `BloodPoolManager`, `SpaceRenderer`, and `DoorInteractionHandler` all restart `SpriteBatch` internally.
- `TextureLimbDrawStrategy` can temporarily restart the batch to apply an effect.
- `CreatureDripManager` uses `Batcher` material transitions inside its own render call.

## Why this matters

- Render-state ownership is hard to reason about.
- Introducing new passes is risky because nested batch assumptions are implicit.
- GPU state changes are distributed rather than centrally controlled.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/BloodPoolManager.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/CreatureDripManager.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/SpaceRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/DoorInteractionHandler.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/Strategies/TextureLimbDrawStrategy.cs`

## Target state

- A small number of explicit world passes own batch lifetime.
- Subsystems render inside caller-owned passes unless they are explicitly declared as a special pass.

## Implementation outline

1. Inventory which subsystems truly require independent batch state.
2. Define explicit pass boundaries for those cases.
3. Remove internal `Begin()` and `End()` calls from subsystems that can render inside caller-managed passes.
4. Isolate special-effect material cases behind explicit pass transitions.

## Validation focus

- Verify no unbalanced batch transitions remain.
- Verify sampler-state-sensitive visuals such as floor items, blood pools, and ellipse-clipped limbs still render correctly.