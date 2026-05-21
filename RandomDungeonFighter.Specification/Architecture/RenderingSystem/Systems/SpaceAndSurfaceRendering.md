# Space And Surface Rendering

## Scope

This system renders space mode, the surface-to-space departure transition, star fields, planet discs, planet labels, and the optional player sprite inside the space view.

## Main classes

- `SpaceRenderer`
- `DungeonRenderCoordinator`
- `DungeonTileRenderer` (player draw delegate for space mode)

## Rendered world things

- Deterministic star fields
- Planet discs with perspective scaling
- Planet labels or edge indicators
- Departure-transition stars and shrinking planet disc
- Player sprite when space mode still wants a player visual

## How it works

- `DungeonRenderCoordinator.Render()` exits early into `SpaceRenderer.DrawSpaceView()` whenever `GameSessionController.IsSpaceMode` is active.
- In surface mode, `DrawBasicTilePath()` invokes `DrawDepartureTransition()` before the main tile pass so the surface fades into space visuals as altitude rises.
- `SpaceRenderer` uses sphere-region data from the session controller and player-relative coordinates from the current world to hash star locations and project planets.
- The player draw is injected as a delegate so space mode can optionally reuse `DungeonTileRenderer.DrawPlayerSprite()`.

## Data Flow Diagram

```mermaid
flowchart LR
    Session[GameSessionController]
    World[SegmentWorld and player position]
    Coord[DungeonRenderCoordinator]
    Space[SpaceRenderer]
    Stars[Star field]
    Planets[Planet discs]
    Labels[Planet labels]
    Player[Optional player delegate]
    Batch[SpriteBatch]

    Session --> Space
    World --> Space
    Coord --> Space
    Space --> Stars
    Space --> Planets
    Space --> Labels
    Space --> Player
    Stars --> Batch
    Planets --> Batch
    Labels --> Batch
    Player --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Coord as DungeonRenderCoordinator
    participant Space as SpaceRenderer
    participant Player as DungeonTileRenderer.DrawPlayerSprite

    Coord->>Coord: Detect IsSpaceMode or SurfaceAltitude
    alt Space mode
        Coord->>Space: DrawSpaceView(spriteBatch, origin, drawPlayer)
        Space->>Space: DrawStarField()
        Space->>Space: DrawSpacePlanets()
        opt player delegate supplied
            Space->>Player: drawPlayer(spriteBatch, origin)
        end
        Space->>Space: DrawPlanetLabels()
    else Surface departure transition
        Coord->>Space: DrawDepartureTransition(spriteBatch)
        Space->>Space: DrawTransitionStarField()
        Space->>Space: DrawDeparturePlanetDisc()
    end
```

## Audit notes

- `SpaceRenderer` snapshots `tileSize` and `SegmentWorld` in its constructor instead of reading live values the way other renderers do.
- Space mode bypasses most of the coordinator's shared world-pass infrastructure, so debug and overlay behavior is not naturally shared.