# F1 - Coordinate Space Contracts

**Status:** Proposed  
**Priority:** Highest  
**Depends on:** none

## Problem

The codebase currently uses the same structural types to encode different coordinate meanings:

- `SegmentAddress` means segment index in some places, absolute tile address in others, and tile-grid index elsewhere.
- `LocalPosition` means segment-local position in some systems and absolute world tile position in others.
- `WorldEntity.X/Y/Z` are documented as local delegates over `Position`, but several runtime systems store absolute values through them.

That makes generic code unsafe. A caller cannot know whether `X` means local tile, absolute tile, or something else without already knowing the owning subsystem.

## Goal

Create an explicit, sanctioned coordinate model so each type has one meaning and each subsystem declares which space it owns.

## Target contracts

### 1. `SpatialCoordinate`

Use only for entities that have universal world presence in the sparse segment grid.

Rules:

- `SegmentAddress` is always the true segment index.
- `LocalPosition` is always local tile-space within that segment.
- `WorldEntity.X/Y/Z` remain delegates over the true local position only.

Primary owners:

- player,
- movable creatures,
- dropped resource chunks,
- floor-item proxies if the universal-grid approach is retained.

### 2. `AbsoluteTileCoordinate`

Introduce a dedicated absolute-tile type for celestial-body and dungeon-grid systems.

Suggested shape:

```text
readonly record struct AbsoluteTileCoordinate(long X, long Y, long Z)
```

Primary owners:

- `VoxelGeometryState`,
- `VoxelStructureState`,
- `SphereDungeonLayout`,
- `DoorInstance` and door geometry queries.

Do not encode this space through `SegmentAddress`.

### 3. `LocalTileCoordinate`

Introduce a dedicated active-segment local tile type, or at minimum a named helper boundary, for segment-local grid work.

Suggested shape:

```text
readonly record struct LocalTileCoordinate(float X, float Y)
```

Primary owners:

- `SegmentWorld`,
- `TileMap`,
- `DensityMap`,
- render-phase local projection helpers.

### 4. `ScreenSpaceProjector`

Create one projection service that owns:

- absolute world tile -> screen pixel,
- spatial coordinate -> absolute tile -> screen pixel,
- current-view segment offset math,
- anchor conventions.

This should replace independent formulas in `PlayerContext`, `DungeonTileScreenMath`, and controller-local helpers.

## Required code changes

### Add new types and adapters

1. Add `AbsoluteTileCoordinate` in Core.
2. Add conversion helpers between:
   - `SpatialCoordinate` <-> `AbsoluteTileCoordinate`
   - `AbsoluteTileCoordinate` <-> current segment-local tile view
3. Keep conversion logic in one place, not in controllers and renderers.

### Make type ownership explicit

1. Update XML comments on `SpatialCoordinate`, `WorldEntity`, and `LocalPosition` to match the enforced contract.
2. Remove comments that describe absolute positions as "within the current segment".
3. Mark any remaining legacy overload paths obsolete until migrated.

### Remove semantic overloading

1. Stop storing absolute tile values in `SegmentAddress` for door state.
2. Stop storing absolute tile values in `LocalPosition` for floor proxies.
3. Stop treating `Tile.Position.Segment` as a grid index container; either:
   - replace `Tile.Position` with an explicit tile-grid type, or
   - stop inheriting `Tile` from `WorldEntity` if tile grid data is all that is required.

## Migration guidance

This change should be done as a replacement, not as a permanent compatibility layer.

Recommended migration sequence:

1. Add the new explicit types and converters.
2. Convert consumers file-by-file behind the new adapters.
3. Delete old ambiguous helpers once the final caller migrates.

Do not add another long-lived helper that merely renames the same ambiguous data.

## Acceptance criteria

1. No type in active gameplay code stores two different coordinate meanings.
2. `WorldEntity.X/Y/Z` are true local coordinates everywhere they are used.
3. Door code no longer encodes absolute tiles via `SpatialCoordinate.Position.Segment`.
4. New code can determine the coordinate space of a value from its type alone.

## Required tests

1. Conversion round-trip tests between `SpatialCoordinate` and `AbsoluteTileCoordinate`.
2. Negative-coordinate and cross-segment boundary tests.
3. Contract tests that fail if a `WorldEntity` is initialized with out-of-range local coordinates without an explicit conversion.