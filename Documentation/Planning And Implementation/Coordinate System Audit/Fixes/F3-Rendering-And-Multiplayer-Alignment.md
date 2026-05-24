# F3 - Rendering And Multiplayer Alignment

**Status:** Proposed  
**Priority:** High  
**Depends on:** `F1-Coordinate-Space-Contracts.md` and the entity normalization work from `F2-Entity-Spatial-Normalization.md`

## Problem

The render layer currently has more than one world-to-screen contract and repeats segment-offset math across many files.

Verified examples from the audit:

- `DrawPlayerSprite` and `DrawMonsters` treat screen position as `origin + local * tileSize`.
- `PlayerContext.WorldToScreen` subtracts `tileSize * 0.5f` on Y.
- `DungeonTileScreenMath.WorldTileToScreenPixel` does not.
- `DungeonTileRenderer.DrawRemotePlayers` ignores `SegX/SegY/SegZ` even though `PlayerState` carries them.

This creates visual drift risk and already leaves multiplayer rendering incomplete.

## Goal

Create one projection path for world-to-screen conversion and make multiplayer rendering fully segment-aware.

## Target state

### Single projection authority

Create a dedicated projection service, for example:

```text
WorldScreenProjector
    ScreenFromAbsoluteTile(...)
    ScreenFromSpatialCoordinate(...)
    LocalViewFromAbsoluteTile(...)
```

The service should own:

- segment offset calculation,
- tile-size scaling,
- camera offset,
- anchor convention.

Every rendering and hit-test path should use that service.

### Explicit anchor policy

Document whether the projector returns:

- tile centre,
- sprite centre,
- or another explicit anchor.

The current code implicitly mixes at least two anchor expectations. This must be replaced by one named policy.

### Segment-aware remote players

Remote-player rendering must consume the full `PlayerState`:

1. reconstruct a `SpatialCoordinate`,
2. convert to absolute tile or view-local coordinates with the same shared projector,
3. remove any origin-only assumptions.

## Required code changes

### Rendering

Update these paths to consume the shared projector:

- `PlayerContext.WorldToScreen`
- `DungeonTileScreenMath`
- `DungeonTileRenderer` local screen-position calculations
- `DoorInteractionHandler.GetDoorHingeScreen`
- `FloorDropRenderer`
- `PickupClickResolver` where render-space hit bounds depend on local projection
- debug overlays and blood/effect anchor helpers

### Multiplayer

1. Replace `DrawRemotePlayers` local-only math with segment-aware projection.
2. Remove or isolate the legacy `UpdateLocalPlayer(float x, float y)` path.
3. Ensure all active gameplay loops send the full spatial position.

### Duplication cleanup

Delete repeated copies of:

```text
segOffsetX = seg.SegX * segSize
segOffsetY = seg.SegY * segSize
```

Call a shared helper instead.

## Acceptance criteria

1. There is one approved world-to-screen projection path in the gameplay renderer.
2. Player, monsters, doors, drops, particles, and combat feedback all agree on the same world anchor convention.
3. Remote players render correctly when they are not in the local origin segment.
4. No controller or renderer contains ad hoc segment-offset math unless it is the shared helper implementation itself.

## Required tests

1. `PlayerContext` or projector tests that compare player draw position with feedback/projected position.
2. Cross-segment render tests for monsters, placed items, and remote players.
3. Regression tests for door hinge projection.
4. Multiplayer tests confirming that `PlayerState(SegX, SegY, SegZ, X, Y)` renders the same as the equivalent canonical player position.