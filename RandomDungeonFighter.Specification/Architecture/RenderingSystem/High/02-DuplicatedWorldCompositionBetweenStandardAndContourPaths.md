# Duplicated World Composition Between Standard And Contour Paths

## Summary

`DungeonRenderCoordinator.DrawBasicTilePath()` and `DrawContourMaskPath()` both perform their own world composition. Each branch owns parts of floor and wall rendering, floor holes, creature sequencing, door drawing, drop ordering, and debug overlays.

## Current implementation shape

- The standard path performs tile loops, floor chunks, creatures, doors, debug overlays, and late overlays.
- The contour path rebuilds much of the same composition under stencil-state control.
- Debug and interaction rendering are partly repeated in both branches.
- Draw-order changes must be mirrored manually across both branches.

## Why this matters

- This is the clearest DRY failure in the rendering system.
- It increases the chance that contour mode and standard mode drift apart behaviorally.
- It makes render-order refactors expensive because one conceptual change touches multiple large methods.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs` - owns both duplicated branches.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileRenderer.cs` - supplies shared world passes that are not yet reused uniformly.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/ContourRenderer.cs` - stencil and contour helper that should wrap shared passes rather than force a second composition path.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DebugOverlayRenderer.cs` - repeated overlay calls are spread across both branches.
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/DoorInteractionHandler.cs` - door pass is invoked from both world-composition shapes.
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs` - floor-drop sequencing is duplicated across branches.

## Target state

- The coordinator exposes reusable render phases such as background, floor objects, creatures, doors, debug overlays, and late overlays.
- Contour rendering applies stencil state around shared phases instead of replaying a second bespoke world path.

## Implementation outline

1. Define the common world phases that exist in both standard and contour rendering.
2. Extract those phases into small coordinator methods or a dedicated pass graph helper.
3. Make the standard path call the shared phases directly.
4. Make the contour path wrap only the relevant shared phases in stencil state.
5. Centralize late debug and interaction overlays after branch-specific world drawing finishes.

## Validation focus

- Compare standard mode and contour mode for doors, drops, monsters, player, floor holes, and debug overlays.
- Verify no branch-specific ordering regressions are introduced while extracting shared passes.