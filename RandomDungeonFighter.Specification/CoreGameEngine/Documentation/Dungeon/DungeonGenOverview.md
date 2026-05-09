# DungeonGen Pipeline Overview

This document describes every file and method in the `DungeonGen` folder, ordered by their role in the dungeon generation pipeline.

---

## Pipeline Order

```
SegmentAllocation
    └─► SphereDungeonGenerator  (orchestrator)
            ├─► DungeonLevelGenerator  (per-level, per-dungeon)
            │       ├─► PlacementGrid
            │       └─► RoomShapeGenerator
            ├─► StairGenerator  (between levels + surface entries)
            └─► SphereDungeonLayout  (output metadata)

DungeonStructures  (shared enums + record types — used by all of the above)
DungeonPreviewData (debug/preview — ApplyZSliceToMap, separate concern)
```

---

## 1. `SegmentAllocation.cs`

Determines which spatial segments within a celestial body sphere are eligible to contain dungeon content.  Runs once before any room/corridor placement.

| Method | Description |
|---|---|
| `Compute(sphere, config, segSize, rng)` | Iterates over every segment in the sphere's bounding box, tests whether each segment overlaps the sphere volume, and marks a configurable percentage of overlapping segments as *allocated*. Returns a `SegmentAllocation` instance. |
| `IsSegmentAllocated(SegmentAddress)` | Returns `true` if the given segment was selected during `Compute`. Used as a placement guard throughout all generators. |
| `IsTileInAllocatedSegment(absX, absY, absZ, segSize)` | Converts absolute tile coordinates to a segment address and delegates to `IsSegmentAllocated`. Convenience wrapper used inside tight placement loops. |

---

## 2. `SphereDungeonGenerator.cs`

Top-level orchestrator.  Drives the entire generation pass for a single celestial body and returns the finished `VoxelDigState` + `SphereDungeonLayout`.

| Method | Description |
|---|---|
| `Generate(sphere, config, segSize, seed)` | Main entry point. Computes the global Z range, chooses dungeon count, distributes surface entries using a Fibonacci sphere (golden-angle spiral), allocates per-dungeon Z bands, calls `AllocateLevelsForDungeon`, then drives `DungeonLevelGenerator` and `StairGenerator` for each level. Finishes by calling `CarveSurfaceEntries` for each dungeon. |
| `AllocateLevelsForDungeon(...)` | Picks Z-slice positions for a single dungeon's levels within its allocated Z band. Spaces them using a jittered interval, verifies each candidate Z has an allocated segment, and confirms the cross-section radius is large enough to hold rooms. |
| `CarveSurfaceEntries(...)` | Finds the level closest to the surface entry point, locates the room on that level most aligned with the entry normal, then calls `StairGenerator.CarveStaircase` to connect the surface to that room. Also writes surface voxel markers into `VoxelDigState` for the underground/overground transition tiles. |

---

## 3. `DungeonLevelGenerator.cs`

Generates one horizontal dungeon level using a queue-based growth algorithm.  Instantiated once per level per dungeon by `SphereDungeonGenerator`.

| Method | Description |
|---|---|
| `Generate(entranceX, entranceY, entranceDir)` | Seeds the work queue with an entrance junction, then pops items until the queue is empty or room/corridor budgets are exhausted. Dispatches to `TryPlaceRoom`, `TryPlaceCorridor`, and `TryPlaceJunction`. Calls `PlaceDoorsAroundRoom` after every successful room. |
| `TryPlaceRoom(x, y, dir, depth)` | Asks `RoomShapeGenerator` for a candidate room shape, verifies it fits inside the sphere cross-section and allocated segments, then writes all room tiles to `VoxelDigState` and records the room in `SphereDungeonLayout`. Pushes new corridor seeds for each room wall. |
| `TryPlaceCorridor(x, y, dir, depth)` | Computes the corridor bounding box via `PlacementGrid.CorridorBounds`, checks for sphere + segment overlap, writes corridor tiles, and pushes a junction seed at the far end. |
| `TryPlaceJunction(x, y, dir, depth)` | Places a junction tile and one or more outgoing corridors. Skips `SetJunction`/`SetDirection` on tiles already marked as stairs (preserves stair pad travel direction). |
| `PlaceDoorsAroundRoom(room)` | Scans each wall tile of the placed room; wherever a corridor tile is adjacent, inserts a door record in `SphereDungeonLayout`. |
| `PlaceSurfaceEntry(...)` | Marks a specific tile as a surface-entry junction (`JunctionType.DungeonEntranceStairs`) on level 0 of a dungeon. |

### Key output property

| Property | Description |
|---|---|
| `StairsOut` | List of `StairSeedInfo` records populated during generation; consumed by `SphereDungeonGenerator` to connect levels with staircases. |

---

## 4. `PlacementGrid.cs`

Stateless spatial utility library.  No mutable state — all methods are static helpers used by `DungeonLevelGenerator`.

| Method | Description |
|---|---|
| `CanPlace(digState, absX, absY, absZ, w, h)` | Returns `true` if every tile in the `w×h` footprint is currently empty (not yet dug). Two overloads: one for rectangles, one for an explicit list of tile offsets. |
| `CorridorBounds(x, y, dir, length, width)` | Computes the axis-aligned bounding box of a corridor segment given its origin, direction, length, and width. |
| `CorridorEnd(x, y, dir, length)` | Returns the far-end tile coordinate of a corridor, used to seed the next junction. |
| `Opposite(dir)` | Returns the cardinal direction 180° from the input. |
| `TurnRight(dir)` / `TurnLeft(dir)` | Returns the direction 90° clockwise / counter-clockwise. |
| `GetJunctionOutputs(dir, junctionType)` | Given an incoming direction and junction type (T, L, Cross, etc.), returns the list of outgoing directions that should be seeded. |

---

## 5. `RoomShapeGenerator.cs`

Produces the set of tile offsets that define a room's floor area.  Called by `DungeonLevelGenerator.TryPlaceRoom`.

| Method | Description |
|---|---|
| `Generate(rng, config)` | Randomly selects a room shape type (rectangle, circle, polygon) within the configured size bounds and delegates to the appropriate sub-method. Returns a `RoomShape` containing tile offsets and dimensions. |
| `GenerateRectangle(rng, minW, maxW, minH, maxH)` | Produces a filled rectangular tile set. |
| `GenerateCircle(rng, minR, maxR)` | Produces a filled circle via midpoint algorithm. |
| `GeneratePolygon(rng, sides, minR, maxR)` | Produces a filled convex polygon by rasterising the interior of an n-sided regular polygon with optional random vertex perturbation. |
| `GetWallTiles(shape)` | Returns the perimeter (wall) tiles of a shape — tiles in the shape that have at least one empty (non-shape) neighbour. Used by door placement. |
| `DirectionOffset(dir)` | Maps a `CardinalDirection` to a `(dx, dy)` pair. |

---

## 6. `StairGenerator.cs`

Carves the vertical transitions between dungeon levels and from the surface to the first level.

| Method | Description |
|---|---|
| `CarveStaircase(sphere, segSize, digState, allocation, startX, startY, upperZ, lowerZ, width, dir, origin)` | Carves a sloped staircase from `upperZ` down to `lowerZ`. Computes the number of treads from the Z difference, writes each tread as a `Stairs` tile with the correct travel direction, then calls `CarveStairPad` at both ends. |
| `CarveStairPad(digState, x, y, z, width, dir, junctionType)` | Places a 1-tile-deep pad (flat landing) at the top or bottom of a staircase. Writes a junction tile with the stair's travel direction, ensuring that the direction is not overwritten by a subsequent `TryPlaceJunction` call (the `IsStairs` guard in `DungeonLevelGenerator` enforces this). |

---

## 7. `SphereDungeonLayout.cs`

Pure data container.  Populated by all generators; consumed by the rendering pipeline and gameplay systems.

| Record / Property | Description |
|---|---|
| `LevelInfo` | Absolute Z, world Z, cross-section radius in tiles, dungeon index, and level index for one horizontal level. |
| `RoomInfo` | Center tile coords, half-extents, level index, dungeon index, and shape type for one placed room. |
| `CorridorInfo` | Start/end tile coords, width, direction, level index, and dungeon index for one corridor segment. |
| `JunctionInfo` | Tile coords, junction type, incoming direction, level index, and dungeon index. |
| `DoorInfo` | Tile coords, facing direction, and the room/corridor it connects. |
| `EntryInfo` | Absolute tile coords of a surface entry point and the dungeon index it belongs to. |
| `DungeonInfo` | Summary record: dungeon index, level count, room count. |
| `AllocatedSegments` | `HashSet<SegmentAddress>` — segments used by this dungeon (subset of `SegmentAllocation`). |
| `TotalVoxelsDug` | Final voxel count written at the end of `SphereDungeonGenerator.Generate`. |

---

## 8. `DungeonStructures.cs`

Shared enums and lightweight record types referenced by every other file in the pipeline.

| Type | Description |
|---|---|
| `CardinalDirection` | `North`, `East`, `South`, `West`. |
| `JunctionType` | `T`, `L`, `Cross`, `DeadEnd`, `DungeonEntranceStairs`, etc. — controls which outgoing directions are opened from a junction. |
| `RoomShapeType` | `Rectangle`, `Circle`, `Polygon`. |
| `PlacedCorridor` | Value record: start/end absolute coords, width, direction, level/dungeon index. |
| `PlacedJunction` | Value record: coords, type, direction, level/dungeon index. |
| `PlacedRoom` | Value record: center coords, half-extents, shape type, level/dungeon index. |
| `PlacedDoor` | Value record: coords, facing direction, connected room/corridor id. |
| `PlacedStairs` | Value record: top/bottom coords, width, direction, origin junction type. |
| `StairSeedInfo` | Transient record passed from `DungeonLevelGenerator` to `SphereDungeonGenerator` to trigger staircase carving. |

---

## 9. `DungeonPreviewData.cs` *(debug / preview only)*

Not part of the core generation pipeline.  Used by `DungeonGenerationScene` (GraphicsEngine) to render a 2-D top-down slice of the voxel data for visual debugging.

| Method | Description |
|---|---|
| `ApplyZSliceToMap(digState, layout, absZ, segSize, tileMap)` | Reads every voxel at the given Z and maps it to a tile-map cell using junction type, corridor direction, room flag, stair flag, etc. Also draws level labels and boundary indicators. |
| `ComputeZSlice(...)` | Helper that determines which layout elements intersect a given Z plane and returns structured slice data for the renderer. |

---

## Dead Code (safe to delete)

These files and methods have **zero references** in the active codebase.

| File / Method | Reason obsolete |
|---|---|
| `DungeonGenerator.cs` | Original flat-tilemap generator replaced by `SphereDungeonGenerator`. Entire file is unreferenced. |
| `ConnectivityValidator.cs` | BFS connectivity checker written for `DungeonGenerator`. Never called. Entire file is unreferenced. |
| `DungeonDensityGenerator.Generate(...)` *(first overload)* | Replaced by `Generate2`. Only `Generate2` is called by `SphereDungeonGenerator`. |
