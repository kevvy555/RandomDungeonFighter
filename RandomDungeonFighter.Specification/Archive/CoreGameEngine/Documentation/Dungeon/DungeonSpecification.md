# Dungeon Generation Specification

## Table of Contents

1. [Overview](#1-overview)
2. [Universe Architecture](#2-universe-architecture)
3. [Celestial Body Construction](#3-celestial-body-construction)
4. [Segment Grid System](#4-segment-grid-system)
5. [Sphere Dungeon Generation Pipeline](#5-sphere-dungeon-generation-pipeline)
6. [Phase 1 — Level Allocation](#6-phase-1--level-allocation)
7. [Phase 2 — Room Placement](#7-phase-2--room-placement)
8. [Phase 3 — Room Carving](#8-phase-3--room-carving)
9. [Phase 4 — Passage Carving (MST + Loops)](#9-phase-4--passage-carving-mst--loops)
10. [Phase 5 — Inter-Level Staircases](#10-phase-5--inter-level-staircases)
11. [Phase 6 — Surface Entries](#11-phase-6--surface-entries)
12. [Voxel Dig State](#12-voxel-dig-state)
13. [Segment Content Generation](#13-segment-content-generation)
14. [Dungeon Preview System](#14-dungeon-preview-system)
15. [Complete Input Variable Reference](#15-complete-input-variable-reference)

---

## 1. Overview

The dungeon generation system creates dungeons **inside spherical celestial bodies** within a 3D spatial grid universe. The process works in two conceptual stages:

1. **Spatial Setup** — A region hierarchy (Galaxy → Solar System → Celestial Body) is constructed from spherical shapes placed at specific 3D positions in the universal segment grid.
2. **Dungeon Carving** — `SphereDungeonGenerator` pre-carves rooms, passages, staircases, and surface entries into a `VoxelDigState` for each celestial body sphere. The existing rendering pipeline then interprets dug voxels as walkable floor and undug voxels as solid rock.

The generation is **fully deterministic** — the same `Seed` always produces the same universe, celestial bodies, and dungeon layouts.

---

## 2. Universe Architecture

The universe uses a **flat sparse 3D segment grid** with uniform segment sizes. Hierarchy is **metadata, not nested spatial volumes**:

```
Universe (implicit)
  └─ Galaxy           (named region, RegionType.Galaxy)
       └─ Solar System    (named region, RegionType.SolarSystem)
            ├─ Celestial Body 1  (RegionType.CelestialBody, SphereRegionShape)
            ├─ Celestial Body 2  (RegionType.CelestialBody, SphereRegionShape)
            ├─ ...
            └─ Celestial Body 6  (RegionType.CelestialBody, SphereRegionShape)
```

### Region Types

| Type | Purpose |
|------|---------|
| `Galaxy` | Top-level container. Bounds cover all child regions. |
| `SolarSystem` | Groups celestial bodies. Same bounds as Galaxy in single-system mode. |
| `CelestialBody` | A physical sphere (planet, moon, asteroid, star). Bounds = sphere AABB. |
| `Dungeon` | Reserved for rectangular multi-segment layouts (`DungeonLayout.Generate`); not used by the celestial-body desktop start path. |

### Key Classes

| Class | Role |
|-------|------|
| `Region` | Named, typed, bounded group of segments. Has `Id`, `Name`, `Type`, `Bounds`, `Shape`, `DerivedSeed`, `Parent`, `Children`. |
| `RegionType` | Extensible named classification (`Galaxy`, `SolarSystem`, `CelestialBody`, `Dungeon`, etc.). |
| `RegionBounds` | Axis-aligned bounding box in segment coordinates (`Min`, `Max` as `SegmentAddress`). |
| `IRegionShape` | Defines spatial shape — `Overlaps(address)` for segment-level tests, `ComputeTileMask(address, size)` for tile-level boundary masks. |
| `SphereRegionShape` | Implements `IRegionShape` for spherical celestial bodies. |
| `AabbRegionShape` | Default shape matching the region's `Bounds` when no explicit shape is provided. |

---

## 3. Celestial Body Construction

Entry point: `GameSession.CreateOnCelestialBody(EntityId characterId, SessionConfig config, int minRadius, int maxRadius)`

### 3.1 Planet Radius Selection

A seeded RNG (`seed ^ 0x3A7F1B2C`) produces deterministic radii for each body:

```
int PickRadius() => minRadius >= maxRadius ? minRadius : planetRng.Next(minRadius, maxRadius + 1)
```

**Input variables:**

| Variable | Source | Default | Description |
|----------|--------|---------|-------------|
| `minRadius` | `GenerationController.MinPlanetSize` | 2 | Minimum sphere radius in segment-coordinate units |
| `maxRadius` | `GenerationController.MaxPlanetSize` | 4 | Maximum sphere radius in segment-coordinate units |
| `config.Seed` | `GenerationController.BuildConfig(seed)` | `Environment.TickCount` | Master seed for all generation |

### 3.2 Hard-Coded Celestial Bodies

Six celestial bodies are always created at fixed 3D positions (segment-coordinate space):

| # | Name | Center (X, Y, Z) | Seed Derivation GUID |
|---|------|-------------------|----------------------|
| 1 | *User-configured* (`config.CelestialBodyName`) | (0.5, 0.5, 0.5) | `Guid.Empty` |
| 2 | Nearby Moon | (10.5, 0.5, 0.5) | `00000000-0000-0000-0000-000000000001` |
| 3 | Gas Giant | (0.5, 14.5, 0.5) | `00000000-0000-0000-0000-000000000002` |
| 4 | Ice World | (-8.5, -5.5, 8.5) | `00000000-0000-0000-0000-000000000003` |
| 5 | Mining Asteroid | (5.5, 3.5, -6.5) | `00000000-0000-0000-0000-000000000004` |
| 6 | Distant Star | (22.5, 0.5, 16.5) | `00000000-0000-0000-0000-000000000005` |

Each body's centre is placed at the **centre of a segment** (hence the `+0.5` offsets). The `0.5` ensures the sphere is centred within the origin segment's unit cube.

### 3.3 Region Hierarchy Construction

```
Galaxy (bounds = union of all 6 sphere bounding boxes)
  └─ SolarSystem (same bounds)
       ├─ Body1 (bounds = sphere1.BoundingBox, shape = sphere1Shape)
       ├─ Body2 (bounds = sphere2.BoundingBox, shape = sphere2Shape)
       ├─ ...
       └─ Body6 (bounds = sphere6.BoundingBox, shape = sphere6Shape)
```

- Galaxy/SolarSystem bounds are computed via `RegionBounds.Union` across all 6 spheres.
- Each celestial body's bounds = the AABB of its `SphereRegionShape`.
- Child regions are linked via the `parent` constructor parameter, which automatically calls `parent.Children.Add(this)`.

### 3.4 Seed Derivation Chain

```
MasterSeed (config.Seed)
  → Galaxy.DerivedSeed    = DeriveRegionSeed(config.Seed, Guid.Empty)
    → SolarSystem.DerivedSeed = DeriveRegionSeed(Galaxy.DerivedSeed, Guid.Empty)
      → Body1.DerivedSeed = DeriveRegionSeed(SolarSystem.DerivedSeed, Guid.Empty)
      → Body2.DerivedSeed = DeriveRegionSeed(SolarSystem.DerivedSeed, moonSeedId)
      → ...
```

`SeedDeriver.DeriveRegionSeed` uses: `hash = parentSeed * 397 ^ regionId.GetHashCode()` (unchecked).

Each body's `DerivedSeed` is then passed to `SphereDungeonGenerator.Generate()` as the generation seed.

---

## 4. Segment Grid System

### 4.1 Coordinate System

Every segment occupies a **unit cube** in segment-coordinate space:
```
Segment at address (SX, SY, SZ) occupies [SX, SX+1) × [SY, SY+1) × [SZ, SZ+1)
```

Within each segment, a tile grid of `SegmentSizeTiles × SegmentSizeTiles` tiles provides the actual playable resolution.

**Absolute tile coordinates** bridge between segment space and tile space:
```
absX = segX * segmentSizeTiles + tileX
absY = segY * segmentSizeTiles + tileY
absZ = round(worldZ * segmentSizeTiles)
```

### 4.2 Segment Address

`SegmentAddress` is a `readonly record struct` with `long` coordinates `(SegX, SegY, SegZ)` for an effectively unlimited 3D address space. `SegmentAddress.Origin` = `(0, 0, 0)`.

### 4.3 Segment Size

| Variable | Source | Allowed Values | Default |
|----------|--------|----------------|---------|
| `SegmentSizeTiles` | `SessionConfig.SegmentSizeTiles` | 8, 16, 32, **64**, 128, 256 | 64 |

All segments in a session use the same size (configured via `SegmentSize.AllowedSizes`).

### 4.4 SphereRegionShape and Segment Overlap

`SphereRegionShape` defines:
- **Centre** (`CenterX`, `CenterY`, `CenterZ`) in segment-coordinate space.
- **Radius** in segment-coordinate units.
- **BoundingBox** = AABB computed from `center ± radius` (floored/ceilinged to segment addresses).

`Overlaps(address)`: Quick AABB rejection, then sphere-cube closest-point intersection test.

`ComputeTileMask(address, segmentSizeTiles)`: Returns a `bool[y, x]` mask indicating which tiles within a boundary segment are inside the sphere. Returns `null` if all 8 corners of the segment cube are inside (optimisation: the entire segment is covered).

### 4.5 Content Providers and the Painter's Algorithm

When a segment is generated, the `SpatialManager` resolves the **region stack** (innermost to outermost) and runs a **painter's algorithm**:

1. Walk regions outermost → innermost.
2. Each region's content provider paints its `BaseTileKind` into a `SegmentTileBuffer`, masked by the region's tile mask.
3. The innermost provider then generates full `SegmentContent` from the buffer.

| Provider | BaseTileKind | Behaviour |
|----------|-------------|-----------|
| `SpaceContentProvider` | `Space` (0) | Produces empty walkable void. Density = -1 (floor). |
| `RockContentProvider` | `Rock` (1) | Produces solid rock. `walkable: true` → density = -1 (floor). `walkable: false` → density = +1 (wall). |

For the `CreateOnCelestialBody` path:
- `CelestialBody` regions use `RockContentProvider(walkable: true)` — rock tiles are walkable floor.
- `Galaxy` region uses `SpaceContentProvider` — void outside any body.

The painter's algorithm means: outside the sphere = Space paint, inside the sphere = Rock paint (overrides Space).

---

## 5. Sphere Dungeon Generation Pipeline

Entry point: `SphereDungeonGenerator.Generate(SphereRegionShape sphere, SessionConfig config, int segSize, int seed)`

The generator produces a `GenerationResult` containing:
- `VoxelDigState` — the authoritative sparse set of all carved voxels (rooms, passages, stairs).
- `SphereDungeonLayout` — metadata for debugging, minimap, and diagnostics (level info, room info, surface entries, total voxels dug).

### Constants

| Constant | Value | Description |
|----------|-------|-------------|
| `UsableRadiusFraction` | 0.75 | Only the inner 75% of the sphere radius is used for dungeon placement. |
| `RoomHeightHalf` | 2 | Each room extends ±2 Z levels from its level plane. |
| `BoundaryMargin` | 4 | Minimum tile margin from the sphere boundary for room placement. |
| `MaxPlacementAttempts` | 20 | Maximum random placement attempts per room before giving up. |

### Derived Values

```
usableR = sphere.Radius * 0.75
sphereRadiusTiles = sphere.Radius * segmentSizeTiles
maxAllowedRadius = max(3, floor(sphereRadiusTiles * 0.75 * 0.3))
effectiveMaxRadius = min(config.MaxRoomSize / 2, maxAllowedRadius)
effectiveMinRadius = max(2, min(config.MinRoomSize / 2, effectiveMaxRadius))
```

### Generation Phases

The generator executes 6 sequential phases:

| Phase | Method | Description |
|-------|--------|-------------|
| 1 | `AllocateLevels` | Distribute horizontal Z-slice levels within the usable sphere. |
| 2 | `PlaceRooms` | Place rooms on each level, weighted by cross-section area. |
| 3 | `CarveRoomsForLevel` | Carve room footprints into the VoxelDigState. |
| 4 | `CarvePassagesForLevel` | Connect rooms with passages via MST + extra loop edges. |
| 5 | `CarveInterLevelStairs` | Carve straight staircases between adjacent levels. |
| 6 | `CarveSurfaceEntries` | Create surface entry points and a staircase to the nearest level. |

---

## 6. Phase 1 — Level Allocation

**Method:** `AllocateLevels(sphere, segSize, usableR, levelCount)`

Levels are evenly-spaced horizontal Z-slices within the usable volume of the sphere.

### Input Variables

| Variable | Source | Description |
|----------|--------|-------------|
| `sphere.CenterZ` | `SphereRegionShape` | Z centre of the sphere in segment-coordinate space |
| `sphere.Radius` | `SphereRegionShape` | Sphere radius in segment-coordinate units |
| `segSize` | `SessionConfig.SegmentSizeTiles` | Tiles per segment axis |
| `usableR` | `sphere.Radius * 0.75` | Usable radius (inner 75%) |
| `levelCount` | `rng.Next(config.MinLevelCount, config.MaxLevelCount + 1)` | Target number of levels |

### Algorithm

1. Compute the usable Z range in absolute tile coordinates:
   ```
   minWorldZ = sphere.CenterZ - usableR
   maxWorldZ = sphere.CenterZ + usableR
   minAbsZ = ceiling(minWorldZ * segSize)
   maxAbsZ = floor(maxWorldZ * segSize)
   availableRange = maxAbsZ - minAbsZ
   ```
2. Compute minimum spacing between levels: `minLevelSpacing = RoomHeightHalf * 2 + 2 = 6`
3. Clamp level count: `effectiveLevelCount = min(levelCount, max(1, availableRange / minLevelSpacing))`
4. Space levels evenly: `spacing = availableRange / (effectiveLevelCount + 1)`
5. For each level:
   - Compute `absZ = minAbsZ + round(spacing * (i + 1))`
   - Convert to world coordinates: `worldZ = absZ / segSize`
   - Compute the XY cross-section radius at this Z: `xyRadiusSq = R² - (worldZ - centerZ)²`
   - Skip if `xyRadiusSq ≤ 0` or `xyRadiusTiles < BoundaryMargin + 4` (too narrow)

### Output

`List<LevelInfo>` where each entry contains:

| Field | Type | Description |
|-------|------|-------------|
| `Index` | `int` | Sequential index (0-based) |
| `AbsZ` | `long` | Absolute Z tile coordinate |
| `WorldZ` | `double` | World Z in segment-coordinate space |
| `CrossSectionRadiusTiles` | `double` | Radius of the sphere's circular cross-section at this Z, in tiles |

---

## 7. Phase 2 — Room Placement

**Method:** `PlaceRooms(sphere, config, segSize, rng, levels, minRoomRadius, maxRoomRadius)`

Rooms are distributed across levels **weighted by cross-section area**, then placed using random polar coordinates within each level's circular cross-section.

### Input Variables

| Variable | Source | Description |
|----------|--------|-------------|
| `config.RoomCount` | `SessionConfig` (default: 20) | Total target room count across all levels |
| `config.MinRoomSize` | `SessionConfig` (default: 8) | Minimum room diameter in tiles |
| `config.MaxRoomSize` | `SessionConfig` (default: 24) | Maximum room diameter in tiles |
| `config.MinRoomSpacing` | `SessionConfig` (default: 10) | Minimum distance between room edges |
| `config.MaxRoomSpacing` | `SessionConfig` (default: 100) | Maximum distance for reachability check |
| `config.EnableCircles` | `SessionConfig` (default: true) | Allow circular rooms |
| `config.EnableSquares` | `SessionConfig` (default: true) | Allow square rooms |
| `config.EnableRectangles` | `SessionConfig` (default: true) | Allow rectangular rooms |
| `effectiveMinRadius` | Computed | `max(2, min(MinRoomSize / 2, effectiveMaxRadius))` |
| `effectiveMaxRadius` | Computed | `min(MaxRoomSize / 2, maxAllowedRadius)` |

### Room Count Distribution

For each level:
```
weight = level.CrossSectionRadiusTiles² / totalArea
roomsForLevel = max(1, round(config.RoomCount * weight))
```

Levels near the sphere equator (larger cross-section) receive more rooms.

### Room Shape Selection

The generator builds a list of enabled shape indices:
- 0 = Circle, 1 = Square, 2 = Rectangle
- If no shapes are enabled, all three are used as fallback.
- `EnablePolygons` is accepted but not used in room placement (reserved for future use).

### Room Placement Algorithm

For each room attempt (up to `MaxPlacementAttempts = 20`):

1. **Pick shape type** randomly from enabled shapes.
2. **Pick radius**: `rng.Next(effectiveMinRadius, effectiveMaxRadius + 1)`, clamped to `availableRadius - 2`.
3. **Pick size** based on shape:
   - Circle/Square: `halfW = halfH = radius`
   - Rectangle: `halfW` and `halfH` independently random in `[minRoomRadius, maxRoomRadius]`, clamped.
4. **Pick position** using polar coordinates for uniform disk distribution:
   ```
   maxOffset = availableRadius - max(halfW, halfH)
   angle = rng.NextDouble() * 2π
   dist = sqrt(rng.NextDouble()) * maxOffset    // sqrt for uniform area distribution
   roomAbsX = centerAbsX + round(dist * cos(angle))
   roomAbsY = centerAbsY + round(dist * sin(angle))
   ```
5. **Overlap/spacing check** against all existing rooms on this level:
   - Compute distance² between room centres.
   - **Reject** if distance < `max(halfW, halfH) + max(existing.HalfW, existing.HalfH) + MinRoomSpacing`.
   - **Track reachability**: at least one existing room must be within `MaxRoomSpacing` distance.
6. **Accept** if no overlap and at least one neighbour is within `MaxRoomSpacing`.

### Fallback Guarantee

After placement, any level with zero rooms gets a fallback circular room at the sphere centre with radius `min(3, effectiveMinRadius)`.

### Output

`Dictionary<int, List<PlacedRoom>>` keyed by level index. Each `PlacedRoom` contains:

| Field | Type | Description |
|-------|------|-------------|
| `LevelIndex` | `int` | Which level this room belongs to |
| `CenterAbsX` | `long` | Absolute X tile coordinate of room centre |
| `CenterAbsY` | `long` | Absolute Y tile coordinate of room centre |
| `HalfW` | `int` | Half-width in tiles (X axis) |
| `HalfH` | `int` | Half-height in tiles (Y axis) |
| `IsCircle` | `bool` | True for circular rooms, false for square/rectangle |

---

## 8. Phase 3 — Room Carving

**Method:** `CarveRoomsForLevel(sphere, segSize, digState, level, rooms, layout)`

Each room is carved into the `VoxelDigState` across multiple Z levels for vertical thickness.

### Algorithm

For each room:
1. Add metadata to `SphereDungeonLayout.Rooms`.
2. Carve the room footprint at Z levels `level.AbsZ ± RoomHeightHalf` (i.e., `dz` from -2 to +2, giving **5 Z-layers per room**).

### Footprint Carving (`CarveRoomFootprint`)

For each tile `(dx, dy)` within the room's half-width/half-height:
1. **Circle clipping**: If `IsCircle`, skip tiles where `dx² + dy² > HalfW²`.
2. Compute absolute tile coordinates: `absX = CenterAbsX + dx`, `absY = CenterAbsY + dy`.
3. **Sphere boundary check**: Convert to world coordinates and verify the tile is inside the sphere's XY cross-section at this Z level.
4. Call `digState.SetDug(absX, absY, absZ)` to mark the voxel as carved.

---

## 9. Phase 4 — Passage Carving (MST + Loops)

**Method:** `CarvePassagesForLevel(sphere, config, segSize, rng, digState, level, rooms)`

Passages connect all rooms on each level into a connected graph using a **Minimum Spanning Tree (MST)** plus extra random connections for gameplay variety.

### Input Variables

| Variable | Source | Description |
|----------|--------|-------------|
| `config.MinPassageWidth` | `SessionConfig` (default: 2) | Minimum passage width in tiles |
| `config.MaxPassageWidth` | `SessionConfig` (default: 6) | Maximum passage width in tiles |

### MST Construction (Prim's Algorithm)

1. Start with room 0 in the connected set.
2. Repeatedly find the closest pair (one connected, one unconnected) and carve a passage between them.
3. Continue until all rooms are connected.

### Extra Loop Connections

After the MST, `max(1, rooms.Count / 5)` additional random connections are carved to create loops.

### Passage Carving (`CarvePassage`)

Each passage is an **L-shaped corridor** (two orthogonal axis-aligned runs):

1. Pick a random half-width: `rng.Next(MinPassageWidth / 2, max(MinPassageWidth / 2 + 1, MaxPassageWidth / 2 + 1))`
2. Randomly choose horizontal-first or vertical-first routing.
3. Carve at **3 Z levels** (`level.AbsZ ± 1`) for passage height.
4. Each run carves a horizontal or vertical strip of width `2 * halfWidth + 1` tiles, clipped to the sphere boundary.

---

## 10. Phase 5 — Inter-Level Staircases

**Method:** `CarveInterLevelStairs(sphere, config, segSize, rng, digState, levels, roomsByLevel)`

Staircases connect **adjacent levels** (level `i` to level `i+1`).

### Algorithm

For each pair of adjacent levels:

1. **Find closest room pair**: The room on the upper level closest to a room on the lower level.
2. **Choose cardinal axis**: Stairs run along the axis with the larger room-to-room delta (X or Y). This ensures they appear perfectly straight.
3. **Compute stair geometry**:
   ```
   stairHorizDist = max(dZ, axisDelta)
   stepTiles = max(1, ceiling(stairHorizDist / dZ))
   ```
   Each Z step has a fixed-length horizontal tread of `stepTiles` tiles.
4. **Carve the staircase** (`CarveHorizontalStaircase`): For each Z step from `upperAbsZ` down to `lowerAbsZ`, carve a strip of stair tiles. Stair tiles are marked with `digState.SetStairs(absX, absY, absZ)`.
5. **Clear non-stair tiles** (`ClearNonStairTilesAlongStaircase`): Remove all dug (room/passage) tiles in a generous strip around the staircase at tread Z levels. This ensures only stair tiles are visible at those Z levels — no room floor or passage tiles appear alongside the stairs.
   - Clear margin = `max(room half-sizes) + BoundaryMargin`
   - Any dug voxel that is NOT a stair voxel is removed via `digState.UndoDug()`.
6. **Post-passage**: An L-shaped passage connects the stair endpoint to the lower room at the lower level's Z, without height padding (to avoid creating floor tiles at stair tread Z levels).

### Stair Passage Width

Same randomisation as regular passages: `rng.Next(MinPassageWidth / 2, max(MinPassageWidth / 2 + 1, MaxPassageWidth / 2 + 1))`

---

## 11. Phase 6 — Surface Entries

**Method:** `CarveSurfaceEntries(sphere, config, segSize, rng, digState, levels, roomsByLevel, layout)`

Creates an entry point on the sphere surface where the player starts, with a staircase descending to the nearest dungeon level.

### Entry Point Location

The entry is always placed at the **equatorial spawn point** matching the player's initial surface-mode orientation:
```
theta = π/2, phi = 0  →  normal = (1, 0, 0)  (equatorial, facing +X)
surfaceX = sphere.CenterX + R * 1.0
surfaceY = sphere.CenterY + R * 0.0
surfaceZ = sphere.CenterZ + R * 0.0
```

### Surface Grid Dig

A 2×2 block of surface grid cells at the entry point is marked as dug via `digState.SetSurfaceDug(gPhi, gTheta, absX, absY, absZ)`. The angular step for the surface grid:
```
tileUnit = 1.0 / segSize
angStep = tileUnit / R
```

### Entry Staircase

1. **Find closest level** to the surface entry Z.
2. **Find best-aligned room** on that level (highest dot product with the entry normal direction).
3. Determine upper/lower Z endpoints based on whether the surface is above or below the target level.
4. Carve an axis-aligned staircase from the surface to the room, using `CarveHorizontalStaircase`.
5. Clear non-stair tiles along the staircase (same as inter-level stairs).
6. Carve an L-shaped passage from the stair endpoint to the target room at the level's Z (no height padding).

---

## 12. Voxel Dig State

`VoxelDigState` is the **authoritative data structure** for the underground rendering pipeline. The renderer checks this state at runtime to determine tile appearance.

### Storage

All data is stored as sparse `HashSet` collections of absolute tile coordinate tuples:

| Set | Access | Description |
|-----|--------|-------------|
| `_dugVoxels` | `IsDug(x,y,z)` / `SetDug(x,y,z)` | All carved voxels (rooms, passages, stairs, shafts) |
| `_stairsVoxels` | `IsStairs(x,y,z)` / `SetStairs(x,y,z)` | Stair tiles (subset of dug) |
| `_shaftVoxels` | `IsShaft(x,y,z)` / `SetShaft(x,y,z)` | Vertical shaft tiles (subset of dug) |
| `_dugSurfaceGrid` | `IsSurfaceDug(phi,theta)` / `SetSurfaceDug(...)` | Surface grid cells that have been dug |

`SetStairs` and `SetShaft` both implicitly call `SetDug` (adding to both sets).

`UndoDug(x,y,z)` removes from the dug set only — does **not** affect stairs or shaft sets.

### Rendering Convention

The rendering pipeline uses these density values when converting dig state to displayable tiles:

| Density | Meaning | Appearance |
|---------|---------|------------|
| `≥ 1.5` | Void (outside sphere) | Black/empty |
| `≥ 0.5` | Solid rock (inside sphere, not dug) | Rock texture |
| `≤ -2.5` | Stairs | Stair texture |
| `≤ -1.5` | Shaft | Shaft texture |
| `≤ -0.5` | Dug floor | Floor texture |

---

## 13. Segment Content Generation

When the player enters a segment at runtime, the `SpatialManager` generates content on demand:

1. **Resolve region stack** for the segment address (innermost first).
2. **Painter's algorithm**: Walk regions outermost → innermost, painting `BaseTileKind` into a `SegmentTileBuffer` using each region's tile mask.
3. **Content generation**: The innermost region's provider generates `SegmentContent` from the painted buffer.

### SegmentContent

Contains all gameplay data for a single segment:

| Field | Description |
|-------|-------------|
| `Map` | `DensityMap` — collision/rendering density field |
| `TileMap` | `TileMap` — tile type grid (Wall, Floor, Door) |
| `TileLayer` | `TileLayer` — per-tile game objects (durability, variant, etc.) |
| `World` | `SegmentWorld` — physics/movement for the segment |
| `LevelMaps` | Per-layer density maps (lazy-generated) |
| `LevelTileMaps` | Per-layer tile maps (lazy-generated) |
| `GeneratedLayers` | Boolean array tracking which layers have been generated |
| `TotalLayers` | Number of layers in this dungeon segment |
| `ExposedLayerDepth` | Tracks the topmost exposed layer at each (X, Y) |
| `LayerTileVariants` | Tile texture variant assigned to each layer |
| `LayerHasMap` | Whether each layer has a unique dungeon map or is solid rock |
| `BaseSeed` | Seed for this segment |
| `Config` | SessionConfig used for generation |

### DensityMap Convention

```
density < 0  →  empty/floor (walkable)
density > 0  →  solid/wall (blocked)
density == 0 →  boundary
```

---

## 14. Dungeon Preview System

The preview system (`GenerationController.GeneratePreview` + `DungeonPreviewData`) allows visualising generated dungeons before starting a game session.

### Preview Pipeline

1. `GenerationController.GeneratePreview(seed)` builds a `SessionConfig` and creates the same 6 celestial bodies as `CreateOnCelestialBody`.
2. For each body, calls `SphereDungeonGenerator.Generate(shape, config, segSize, derivedSeed)`.
3. Stores results as `DungeonPreviewData.PlanetPreview(Name, Shape, DigState, Layout)`.

### Z-Slice Rendering

`DungeonPreviewData.ComputeZSlice(planetIndex, absZ, resolution, ...)` produces a flat `float[]` density array (resolution × resolution) for a horizontal cross-section:

1. Maps a square bounding the sphere's full XY extent onto the resolution grid.
2. For each pixel, checks: outside sphere → +2, inside + stairs → -3, inside + shaft → -2, inside + dug → -1, inside + solid → +1.

---

## 15. Complete Input Variable Reference

### SessionConfig Parameters (all configurable via GenerationController)

| Parameter | Type | Default | Range | Used By |
|-----------|------|---------|-------|---------|
| `SegmentSizeTiles` | `int` | 64 | 8, 16, 32, 64, 128, 256 | All phases — converts between world and tile coordinates |
| `Seed` | `int` | `Environment.TickCount` | any | Master seed for all deterministic generation |
| `RoomCount` | `int` | 20 | 1–1000 | Phase 2 — total room budget distributed across levels |
| `MinRoomSize` | `int` | 8 | 1–1000 | Phase 2 — minimum room diameter (halved for radius) |
| `MaxRoomSize` | `int` | 24 | 1–1000 | Phase 2 — maximum room diameter (halved for radius) |
| `MinRoomSpacing` | `int` | 10 | 1–1000 | Phase 2 — minimum edge-to-edge distance between rooms |
| `MaxRoomSpacing` | `int` | 100 | 1–1000 | Phase 2 — maximum distance for reachability constraint |
| `EnableCircles` | `bool` | true | — | Phase 2 — allow circular rooms |
| `EnableSquares` | `bool` | true | — | Phase 2 — allow square rooms |
| `EnableRectangles` | `bool` | true | — | Phase 2 — allow rectangular rooms |
| `EnablePolygons` | `bool` | true | — | *Accepted but not currently used by sphere generator* |
| `MinPassageWidth` | `int` | 2 | 1–20 | Phase 4, 5, 6 — minimum passage/stair width |
| `MaxPassageWidth` | `int` | 6 | 1–20 | Phase 4, 5, 6 — maximum passage/stair width |
| `MinLevelCount` | `int` | 2 | 1–1000 | Phase 1 — minimum number of horizontal Z-slice levels |
| `MaxLevelCount` | `int` | 10 | 1–1000 | Phase 1 — maximum number of horizontal Z-slice levels |
| `GalaxyName` | `string` | "Default Galaxy" | — | Region hierarchy naming |
| `SolarSystemName` | `string` | "Default System" | — | Region hierarchy naming |
| `CelestialBodyName` | `string` | "Dungeon Planet" | — | Region hierarchy naming |
| `DungeonName` | `string` | "The Dungeon" | — | Region hierarchy naming |

### Celestial Body Parameters (GenerationController only, not in SessionConfig)

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `MinPlanetSize` | `int` | 2 | 1–10 | Minimum sphere radius in segment-coordinate units |
| `MaxPlanetSize` | `int` | 4 | 1–10 | Maximum sphere radius in segment-coordinate units |

### Dungeon Extent Parameters (in SessionConfig but NOT used by SphereDungeonGenerator)

The following parameters exist in `SessionConfig` and `GenerationController` but are **only consumed by `DungeonLayout.Generate`** (tests, tooling, previews), **not** by the sphere dungeon generator or the primary `CreateOnCelestialBody` session:

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `MinDungeonWidth` | `int` | 1 | 1–10 | Min dungeon width in segments |
| `MaxDungeonWidth` | `int` | 3 | 1–10 | Max dungeon width in segments |
| `MinDungeonLength` | `int` | 1 | 1–10 | Min dungeon length in segments |
| `MaxDungeonLength` | `int` | 3 | 1–10 | Max dungeon length in segments |
| `MinDungeonHeight` | `int` | 1 | 1–10 | Min dungeon height in segments |
| `MaxDungeonHeight` | `int` | 3 | 1–10 | Max dungeon height in segments |
| `MaxDungeonSegments` | `int` | 12 | 1–1000 | Max total segments in dungeon layout |

### SphereDungeonGenerator Internal Constants

| Constant | Value | Description |
|----------|-------|-------------|
| `UsableRadiusFraction` | 0.75 | Fraction of sphere radius used for dungeon content |
| `RoomHeightHalf` | 2 | Rooms extend ±2 Z levels from the level plane (5 total) |
| `BoundaryMargin` | 4 | Tile margin from sphere boundary for room placement |
| `MaxPlacementAttempts` | 20 | Max attempts to place each room before skipping |

### What Limits the Dungeon Within the Celestial Body

The dungeon is constrained to fit inside the celestial body sphere by these mechanisms:

1. **Usable radius fraction (0.75)**: Levels are only allocated within the inner 75% of the sphere, leaving a solid rock shell around the dungeon.
2. **Boundary margin (4 tiles)**: Room placement is further inset by 4 tiles from the usable cross-section edge.
3. **Cross-section radius check**: At each level's Z, the sphere's circular cross-section radius is computed. Rooms are placed within this circle using polar coordinates and clamped to `availableRadius - max(halfW, halfH)`.
4. **Per-voxel sphere check**: Every individual voxel carve operation (rooms, passages, stairs) verifies the tile's world position is inside the sphere's XY cross-section at that Z before marking it as dug.
5. **Level skip**: Levels where the cross-section is too narrow (`< BoundaryMargin + 4 tiles`) are skipped entirely.
