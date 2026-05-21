# Debug And Interaction Rendering

## Scope

This system renders collision and LOS diagnostics, tile durability, structure information, tile coordinates, door panels and hover highlights, mining raycast lines, and the coordinator's late debug overlays.

## Main classes

- `DebugOverlayRenderer`
- `DoorInteractionHandler`
- `MiningSwingHandler`
- `DungeonRenderCoordinator`

## Rendered world things

- Collision debug shapes
- LOS and durability overlays
- Hovered structure outlines and info panels
- Tile legends and tile coordinates
- Door sprites, door rotations, and hover highlights
- Mining raycast debug lines
- Completion and swing-mode world overlays

## How it works

- `DungeonRenderCoordinator` calls `DebugOverlayRenderer` after the main tile or contour path and again inside dedicated debug branches.
- `DoorInteractionHandler.DrawDoorInstances()` is responsible for both door sprite drawing and the green hover outline on the current door panel.
- `MiningSwingHandler.DrawRaycastDebug()` is a separate late overlay called only when the mining debug toggle is enabled.
- Completion and swing-mode overlays are drawn at the very end of the coordinator render.

## Data Flow Diagram

```mermaid
flowchart LR
    RenderState[ComponentRenderState]
    Session[GameSessionController]
    Mouse[Mouse and hover state]
    Hud[DungeonHudController]
    Coord[DungeonRenderCoordinator]
    Debug[DebugOverlayRenderer]
    Doors[DoorInteractionHandler]
    Mining[MiningSwingHandler]
    Batch[SpriteBatch]

    RenderState --> Coord
    Session --> Debug
    Session --> Doors
    Mouse --> Doors
    Hud --> Coord
    Coord --> Debug
    Coord --> Doors
    Coord --> Mining
    Debug --> Batch
    Doors --> Batch
    Mining --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Coord as DungeonRenderCoordinator
    participant Doors as DoorInteractionHandler
    participant Debug as DebugOverlayRenderer
    participant Mining as MiningSwingHandler

    opt underground world pass
        Coord->>Doors: DrawDoorInstances()
    end
    Coord->>Debug: DrawCollisionDebug()
    Coord->>Debug: DrawLosDebug()
    Coord->>Debug: DrawTileDurability()
    opt underground diagnostics enabled
        Coord->>Debug: DrawStructureHoverOutline()
        Coord->>Debug: DrawStructureInfoPanel()
        Coord->>Debug: DrawTileLegend() and DrawTileCoordinates()
    end
    opt mining raycast debug enabled
        Coord->>Mining: DrawRaycastDebug()
    end
    Coord->>Coord: DrawCompletionOverlay() and DrawSwingModeOverlay()
```

## Audit notes

- Debug overlay calls are scattered across multiple coordinator branches instead of one final debug pass.
- `DoorInteractionHandler` mixes rendering, hover resolution, click interaction, unlocking, combat damage, and sound playback.
- Mining debug drawing is another late overlay path that should likely live under the same debug-render abstraction as other diagnostics.