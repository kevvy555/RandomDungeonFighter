# Frame Orchestration Rendering

## Scope

This system owns frame entry, lazy dependency bootstrap, camera smoothing, render-origin calculation, and render-path selection across space, debug, contour, and standard dungeon passes.

## Main classes

- `DungeonRenderer`
- `DungeonGameScene`
- `DungeonRenderCoordinator`

## Rendered outputs

- Whole-world frame selection
- Camera-relative world origin
- Completion overlay
- Swing-mode overlay

## How it works

- `DungeonRenderer.Render()` is the Nez entry point for gameplay world drawing.
- `DungeonGameScene.RenderDungeon()` ensures all render dependencies are initialized exactly once, then hands the active `SpriteBatch` to `DungeonRenderCoordinator`.
- `DungeonRenderCoordinator` always reads the current world from `GameSessionController` instead of trusting the scene's cached `_world`.
- The coordinator computes camera position, snaps it to whole pixels, stores `LastRenderOrigin`, ticks effect queues, and then selects one of four branches:
  - space mode
  - layer debug view
  - contour mask mode
  - standard world path
- After the branch completes, the coordinator draws late overlays such as floating text, severed limbs, and the completion and swing HUD text.

## Data Flow Diagram

```mermaid
flowchart TD
    SceneLoop[Nez scene loop]
    WorldRenderer[DungeonRenderer]
    Scene[DungeonGameScene.RenderDungeon]
    Load[EnsureLoadedContent]
    Coord[DungeonRenderCoordinator]
    Session[GameSessionController]
    RenderState[ComponentRenderState]
    Hud[DungeonHudController]
    Effects[CreatureConditionEffectsController]
    SpacePath[Space path]
    LayerPath[Layer debug path]
    ContourPath[Contour mask path]
    BasicPath[Standard world path]
    Late[Late overlays]
    Batch[SpriteBatch passes]
    BackBuffer[Back buffer]

    SceneLoop --> WorldRenderer
    WorldRenderer --> Scene
    Scene --> Load
    Load --> Coord
    Session --> Coord
    RenderState --> Coord
    Hud --> Coord
    Effects --> Coord
    Coord --> SpacePath
    Coord --> LayerPath
    Coord --> ContourPath
    Coord --> BasicPath
    Coord --> Late
    SpacePath --> Batch
    LayerPath --> Batch
    ContourPath --> Batch
    BasicPath --> Batch
    Late --> Batch
    Batch --> BackBuffer
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Loop as Nez Scene Loop
    participant WorldRenderer as DungeonRenderer
    participant Scene as DungeonGameScene
    participant Coord as DungeonRenderCoordinator
    participant Tile as DungeonTileRenderer
    participant Debug as DebugOverlayRenderer
    participant Late as Late overlays

    Loop->>WorldRenderer: Render(scene)
    WorldRenderer->>Scene: RenderDungeon(spriteBatch)
    opt content not loaded yet
        Scene->>Scene: EnsureLoadedContent()
    end
    Scene->>Coord: Render(spriteBatch)
    Coord->>Coord: Read world, compute camera, snap origin
    Coord->>Coord: Tick drips and hit bursts
    alt Space mode
        Coord->>Coord: Draw space path
    else Layer debug mode
        Coord->>Tile: DrawLayerDebugView()
        Coord->>Debug: Draw debug overlays
    else Contour mask mode
        Coord->>Coord: DrawContourMaskPath()
    else Standard world path
        Coord->>Coord: DrawBasicTilePath()
    end
    Coord->>Late: Draw floating text, severed limbs, completion and swing overlays
```

## Audit notes

- `DrawBasicTilePath()` and `DrawContourMaskPath()` duplicate most of the same world composition decisions.
- Render-batch ownership is fragmented because the coordinator opens and closes many passes directly instead of composing a smaller number of explicit render phases.
- Effect ticking is injected as callbacks, which keeps the coordinator thin in one sense but hides the real effect-pass boundary.