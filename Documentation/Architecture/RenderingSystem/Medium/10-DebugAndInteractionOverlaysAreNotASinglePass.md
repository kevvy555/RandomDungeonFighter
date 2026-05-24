# Debug And Interaction Overlays Are Not A Single Pass

## Summary

Debug overlays, interaction visuals, mining raycasts, and door highlights are not routed through one late pass. Instead they are spread across standard, contour, and layer-debug branches.

## Current implementation shape

- `DebugOverlayRenderer` calls are repeated across multiple coordinator branches.
- `MiningSwingHandler.DrawRaycastDebug()` is called separately as another late path.
- Door highlight rendering lives inside `DoorInteractionHandler.DrawDoorInstances()` rather than a dedicated interaction overlay pass.

## Why this matters

- Debug behavior can drift between branches.
- It is harder to reason about what is truly the final on-top overlay set.
- New diagnostics risk being added to only one branch.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DebugOverlayRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/DoorInteractionHandler.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/MiningSwingHandler.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonHudController.cs`

## Target state

- One late debug and interaction overlay phase runs after world composition.
- Branches choose whether diagnostics are enabled, but not how they are sequenced.

## Implementation outline

1. Define the final debug and interaction overlay phase.
2. Move repeated overlay calls out of branch-specific code into that phase.
3. Decide whether door highlight belongs to the door renderer or to the late interaction overlay phase.
4. Keep branch-specific logic limited to branch-specific data preparation.

## Validation focus

- Verify debug toggles behave identically in standard, contour, and layer-debug views.
- Verify mining raycasts and door highlights still draw at the intended top layer.