# Layered Spatial Representation — Performance Architecture

## Overview

The game engine uses a **4-layer spatial representation** to balance data fidelity, query speed, and memory efficiency. Each layer serves a specific purpose in the pipeline from voxel truth data to per-frame rendering and collision.

Understanding this architecture is critical for maintaining performance as new spatial features (doors, traps, destructible walls, etc.) are added.

---

## The 4 Layers

### Layer 1 — Sparse HashSet Stores (Static Truth)

**Files:** `VoxelGeometryState.cs`, `VoxelStructureState.cs`

**Data Structures:**
- `HashSet<(long, long, long)>` keyed by world-space voxel coordinates
- `VoxelGeometryState`: `_dugVoxels`, `_shaftVoxels`, `_stairsVoxels`
- `VoxelStructureState`: `_roomVoxels`, `_corridorVoxels`, `_doorVoxels`, `_junctionVoxels`

**Characteristics:**
- O(1) `Contains()` lookups
- Sparse — only stores occupied positions, no wasted memory for empty space
- Source of truth for what has been carved in the world
- Read by: A* pathfinding, line-of-sight checks, structure queries
- Written during: dungeon generation, destruction events

**Performance Profile:** Excellent for point queries. Poor for sequential spatial scans (no cache locality).

---

### Layer 2 — DensityMap Flat Arrays (Baked Collision & Rendering)

**File:** `DensityMap.cs`

**Data Structures:**
- `float[] Density` — wall density values for collision and contour rendering
- `byte[] TileTypes` — tile classification (floor, wall, door frame, etc.)
- Plus 4 additional parallel arrays (distance fields, material IDs, etc.)
- Indexed via `ref At(x, y)` → `Density[(y * Width) + x]`

**Characteristics:**
- Contiguous flat arrays — excellent CPU cache locality for sequential reads
- One DensityMap per loaded segment (up to 25 segments in the 5×5 ring)
- Consumed by `ContourRenderer` (marching squares wall drawing) and `IsWalkable` (player wall collision)
- Rebuilt by the **materialisation pipeline** (`ApplyZSliceToMapAtZ`)

**Performance Profile:** Extremely fast for sequential reads (cache-line friendly). Expensive to rebuild — requires reading all Layer 1 data for the segment and running `BuildDistanceField` (Dijkstra priority queue).

---

### Layer 3 — Entity Objects (Rich State & Behavior)

**Files:** `DoorManager.cs` / `DoorInstance`, `MonsterAI.cs` / `MonsterInstance`, `CollisionService.cs`

**Data Structures:**
- `Dictionary<EntityId, DoorInstance>` — door state, angle, swing direction
- `Dictionary<(int,int,int), EntityId>` — spatial lookup (`_doorsByPosition`)
- Monster instances with position, velocity, AI state
- Circle-vs-circle collision in `CollisionService`

**Characteristics:**
- Rich objects with behavior, state machines, animations
- Spatial queries via dictionary lookups or geometric tests (circle overlap, circle-vs-line-segment)
- Monsters: circle-vs-circle collision entirely at this layer (never touch DensityMap)
- Doors: circle-vs-line-segment collision at this layer via `CollisionService.ResolvePlayerDoorPanelCollisions`
- Door panels are 25% of a tile thick (half-thickness = 0.125 tiles)

**Performance Profile:** O(1) dictionary lookups. Circle-vs-circle collision is O(N) where N is entity count, but N is small (typically < 50). Circle-vs-line-segment door collision is O(D) where D = doors on the Z-level.

---

### Layer 4 — Transient Per-Frame Caches (Bridge Layer)

**Status:** Currently unused. Previously held `_doorPanelBlockedTiles` for bridging door
panel positions into the density map. This was removed when door collision moved to Layer 3.

Layer 4 remains as a design pattern for future use: if a new dynamic entity needs to be
reflected in the density map (e.g., destructible terrain that affects contour rendering),
a per-frame cache built from Layer 3 objects would go here.

---

## Materialisation Pipeline

The materialisation pipeline transforms Layer 1 truth data into Layer 2 flat arrays for collision and rendering.

```
Trigger: Z-level change only (doors no longer affect density maps)
    │
    ├─ For each segment in 5×5 ring (up to 25):
    │   │
    │   ├─ ApplyZSliceToMapAtZ(segment, z)
    │   │   ├─ Read Layer 1 HashSets (IsDug, IsRoom, IsCorridor, etc.)
    │   │   ├─ Write Layer 2 flat arrays (Density, TileTypes)
    │   │   └─ All non-rock tiles (including Door) get density -1 (walkable)
    │   │
    │   └─ BuildDistanceField(segment)
    │       └─ Dijkstra PQ over density values → distance-to-wall field
    │
    └─ Done (no dirty flag needed — only runs on Z-level change)
```

**Cost:** ~25 segments × (tile scan + Dijkstra). Only runs when the player changes Z-level, not during door animations.

---

## Collision Paths Compared

### Player Collision (reads Layer 2 + Layer 3)

```
CharacterMovement.Step()
  → SegmentWorld.MoveWithSlide(dx, dy)
    → TryMove(newX, newY)
      ├─ IsWalkable(x, y)
      │   ├─ IsTileFloor(x, y) → map.Sample(x, y)         [Layer 2 read]
      │   └─ SampleDistanceToWall(x, y) → bilinear interp  [Layer 2 read]
      └─ EntityCollisionCallback(x, y)                      [Layer 3 check]
          ├─ Circle-vs-circle with monsters
          ├─ Circle-vs-line-segment with door panels        [Layer 3 — new]
          └─ Circle-vs-circle with corpses
```

### Monster Collision (reads Layer 1 + Layer 3 only)

```
MonsterAI.UpdateDecisions() [10 Hz]
  → AStarPathfinder.FindPath()
    → geometry.IsDug(x, y, z)                               [Layer 1 read]

MonsterAI.UpdateMovement() [60 Hz]
  → Follow waypoints (simple position interpolation)
  → DoorManager interaction (open/push doors)               [Layer 3 read]

CollisionService.ResolveMonsterMonsterCollisions()
  → Circle-vs-circle for each pair                          [Layer 3 only]

CollisionService.ResolvePlayerMonsterCollisions()
  → Circle-vs-circle player vs each monster                 [Layer 3 only]
```

**Key difference:** Monsters NEVER read from Layer 2. They use Layer 1 for pathfinding and Layer 3 for collision. This is why 50+ moving monsters cause zero performance overhead on the materialisation pipeline.

---

## Door Panel Architecture

### Design: Layer 3 Collision (Same as Monsters)

Door panel collision is handled entirely at Layer 3, using the same entity collision callback
pipeline as monsters and corpses. This means:

- **Door tiles in the density map are always walkable** (density = -1). The tile is just a
  floor tile where a door object sits — it never blocks movement on its own.
- **The door *object* blocks movement**, not the tile. The physical door panel is modelled
  as a thin line segment (25% of a tile thick) from the hinge point outward.
- **Collision is circle-vs-line-segment** (`CollisionService.ResolvePlayerDoorPanelCollisions`),
  resolved in the `EntityCollisionCallback` alongside monster and corpse collision.
- **Door swing animations do NOT trigger materialisation pipeline rebuilds.** The density map
  only rebuilds on Z-level change.

### Why This Works

1. `DrawDoorInstances` renders door sprites from Layer 3 objects — it doesn't read DensityMap
2. `AStarPathfinder` uses Layer 1 (`geometry.IsDug`) directly — doesn't need door panel data
3. `ContourRenderer` shows the open doorway gap, but the door sprite covers it visually
4. Player collision via `EntityCollisionCallback` provides smooth, per-frame geometric testing

### Performance Impact

- **Zero materialisation cost during door animations** — the pipeline only runs on Z-level change
- **O(D) per movement frame** where D = alive doors on the current Z-level (typically < 20)
- Circle-vs-line-segment is ~10 instructions per door — negligible compared to the old
  25-segment × Dijkstra materialisation pipeline

### Door Panel Dimensions

- Panel thickness: 25% of a tile (half-thickness = 0.125 tiles in `CollisionService.DoorPanelHalfThickness`)
- Panel length: `door.Width` tiles (from hinge to tip)
- This allows the player to "creep" into a room as the door slowly swings open

### Tile Rendering

- `VoxelTileType.Door` tiles render using **corridor floor texture** (same as the corridor
  the player approaches from), not a door-specific texture
- The visual door appearance comes entirely from `DrawDoorInstances` (the rotated sprite)

---

## Performance Rules of Thumb

| Rule | Rationale |
|------|-----------|
| Use Layer 1 for point queries | HashSet O(1) is ideal for "is this tile dug?" |
| Use Layer 2 for sequential spatial scans | Flat arrays have CPU cache locality |
| Use Layer 3 for moving/dynamic entities | Objects track their own state; collision is geometric |
| Never bake dynamic state into Layer 2 | Materialisation is expensive; reserve for static geometry |
| Prefer circle/line-segment collision for dynamic objects | Avoids baking dynamic state into static arrays |
| Only run materialisation on Z-level change | The pipeline rebuilds 25 segments — don't trigger for entity movement |

---

## Data Flow Diagram

```
┌─────────────────────────────────────────────────────────┐
│                    LAYER 1 (Truth)                       │
│  VoxelGeometryState    VoxelStructureState               │
│  ┌──────────────┐     ┌───────────────────┐             │
│  │ _dugVoxels   │     │ _roomVoxels       │             │
│  │ _shaftVoxels │     │ _corridorVoxels   │             │
│  │ _stairsVoxels│     │ _doorVoxels       │             │
│  └──────┬───────┘     │ _junctionVoxels   │             │
│         │             └────────┬──────────┘             │
└─────────┼──────────────────────┼────────────────────────┘
          │    Materialisation   │
          │  (Z-level change)    │
          ▼                      ▼
┌─────────────────────────────────────────────────────────┐
│                    LAYER 2 (Baked)                        │
│  DensityMap (per segment)                                │
│  ┌────────────────────────────────────────────┐         │
│  │ float[] Density    byte[] TileTypes        │         │
│  │ float[] DistField  byte[] Materials        │         │
│  └────────────────┬───────────────────────────┘         │
│                   │                                      │
│    ┌──────────────┼──────────────┐                      │
│    ▼              ▼              ▼                       │
│  IsWalkable   ContourRenderer  SampleDistanceToWall     │
│  (walls only) (wall drawing)   (smooth collision)       │
└─────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────┐
│                    LAYER 3 (Entities)                     │
│  ┌─────────────┐  ┌──────────────┐  ┌────────────────┐ │
│  │ DoorManager  │  │ MonsterAI    │  │CollisionService│ │
│  │ DoorInstance │  │ MonsterInst  │  │ circle-vs-circ │ │
│  │             │  │              │  │ circ-vs-lineseg│ │
│  └──────┬──────┘  └──────┬───────┘  └────────────────┘ │
│         │                │                               │
│    DrawDoorInstances  Pathfinding (→ Layer 1)           │
│    (sprite render)    Movement (waypoints)               │
│    Panel collision    EntityCollisionCallback            │
│    Push/Swing logic   (monsters + doors + corpses)      │
└─────────────────────────────────────────────────────────┘
```
