# Environment And Tile Rendering

## Scope

This system renders the dungeon map, surface tiles, underground tiles, stairs, junctions, floor holes, neighbor segments, and stencil-based contour masks.

## Main classes

- `DungeonTileRenderer`
- `DungeonTileTextureManager`
- `ContourRenderer`
- `DungeonTileScreenMath`

## Rendered world things

- Surface grass and snow tiles
- Underground solid and hollow tiles
- Stairs and stair-related junctions
- Neighbor segments for seamless spatial rendering
- Rock cross-section depth layers
- Floor holes and exposed lower layers
- Surface entry overlays and dug overlays

## How it works

- `DungeonRenderCoordinator.DrawBasicTilePath()` decides whether the frame is rendering surface, underground, or rock cross-section content.
- `DungeonTileRenderer.DrawNeighborSegments()` paints adjacent segments before the main map when spatial streaming is active.
- Underground tiles can be drawn through data-driven textures in `DungeonTileTextureManager` or via fallback debug colors when game graphics are disabled.
- `DrawSphereDepthLayers()` adds a curvature effect when looking through a spherical body slice.
- `DrawFloorHoles()` is a separate pass after the main tile loop so exposed lower layers can be drawn with their own depth rules.
- `ContourRenderer` is used both for visual contour lines and for the separate stencil-mask branch in the coordinator.

## Data Flow Diagram

```mermaid
flowchart LR
    Session[GameSessionController]
    World[SegmentWorld and DensityMap]
    Textures[DungeonTileTextureManager]
    Coord[DungeonRenderCoordinator]
    Tile[DungeonTileRenderer]
    Contour[ContourRenderer]
    TilePass[Floor, walls, stairs, and junctions]
    NeighborPass[Neighbor segments and depth layers]
    HolePass[Floor holes and exposed layers]
    Batch[SpriteBatch]

    Session --> Tile
    World --> Tile
    Textures --> Tile
    Coord --> Tile
    Coord --> Contour
    Tile --> NeighborPass
    Tile --> TilePass
    Tile --> HolePass
    Contour --> TilePass
    NeighborPass --> Batch
    TilePass --> Batch
    HolePass --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Coord as DungeonRenderCoordinator
    participant Tile as DungeonTileRenderer
    participant Contour as ContourRenderer

    Coord->>Tile: DrawNeighborSegments()
    opt rock cross-section mode
        Coord->>Tile: DrawSphereDepthLayers()
    end
    Coord->>Tile: Draw surface or underground tile loop
    opt textured underground mode
        Tile->>Tile: DrawUndergroundGameTile() or DrawStairTile()
    end
    opt contour mask enabled
        Coord->>Contour: DrawStencilMask(exterior)
        Coord->>Contour: DrawStencilMask(interior)
        Coord->>Coord: Replay floor and wall passes through stencil states
    end
    Coord->>Tile: DrawFloorHoles()
```

## Audit notes

- `DrawContourMaskPath()` duplicates tile and wall rendering logic instead of reusing `DungeonTileRenderer` passes.
- `DungeonTileRenderer` is responsible for far more than environment tiles, which weakens the environment system boundary.
- World-to-screen math is repeated in multiple classes instead of being owned by one consistent projection service.