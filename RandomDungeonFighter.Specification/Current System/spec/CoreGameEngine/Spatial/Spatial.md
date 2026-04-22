# Spatial Engine

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The spatial engine is the **universal coordinate and world-content system**. It maintains a sparse 3D grid of segments, a region hierarchy (Galaxy → Solar System → CelestialBody), per-segment content generation, player movement and wall collision, entity collision resolution, and A* pathfinding. All coordinates are in tiles unless stated otherwise.

## Architecture

```
SpatialManager
  ├── Dictionary<SegmentAddress, Segment>   (sparse universal grid)
  ├── Dictionary<RegionType, ISegmentContentProvider>
  └── List<Region>  rootRegions             (Galaxy level and above)

Region (nestable tree)
  ├── RegionBounds   (segment-coordinate AABB)
  ├── IRegionShape   (AABB or Sphere)
  └── List<Region>   Children

Segment
  ├── SegmentAddress (long SegX, long SegY, long SegZ)
  ├── SegmentState   (Stub | Generating | Generated | Modified)
  ├── int DerivedSeed
  └── ISegmentContent? Content
```

---

## Segment

The atomic unit of the universe. Every position in the world maps to exactly one segment.

**SegmentAddress:** `readonly record struct (long SegX, long SegY, long SegZ)`. Uses `long` — effectively unlimited address space. Origin = `(0, 0, 0)`.

**SegmentSize:** All segments in a session are uniform cubes.

| Index | Size (tiles) |
|---|---|
| 0 | 8 |
| 1 | 16 |
| 2 | 32 |
| 3 | **64** (default) |
| 4 | 128 |
| 5 | 256 |

**SegmentState lifecycle:**

```
Stub → Generating → Generated
                       ↓ (gameplay modifies content)
                    Modified  (must be persisted; cannot regenerate from seed)
```

- Unmodified generated segments can be discarded and regenerated from `DerivedSeed`.
- `IsModified = true` when any tile is dug, placed, or altered during gameplay.

---

## SpatialManager

Central orchestrator (v4 spatial engine).

**Key responsibilities:**
- Owns the sparse `Dictionary<SegmentAddress, Segment>` — segments only exist when accessed.
- `MaxGeneratedSegments = 256` — upper memory bound on in-memory segments.
- Maintains the region tree; `AddRootRegion` / `ResolveRegions` / `FindAllSphereRegions`.
- Registers `ISegmentContentProvider` per `RegionType` — providers generate segment content on demand.
- `SpatialEvents` event hub — fires segment lifecycle events (created, modified, boundary crossed).

**Region resolution:** `ResolveRegions(address)` returns the ordered list of regions containing the address, most-specific first (CelestialBody → SolarSystem → Galaxy).

---

## Region

Named, typed, bounded grouping of segment coordinates (v4 requirement 4.x).

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | Unique identity |
| `Name` | `string` | e.g. "Milky Way", "Iron Dungeon" |
| `Type` | `RegionType` | Galaxy, SolarSystem, CelestialBody, Dungeon, etc. |
| `Bounds` | `RegionBounds` | Segment-coordinate AABB |
| `Shape` | `IRegionShape` | `AabbRegionShape` or `SphereRegionShape` |
| `DerivedSeed` | `int` | Deterministic from parent seed |
| `Parent` | `Region?` | Null at universe root |
| `Children` | `List<Region>` | Auto-populated on construction |
| `Metadata` | `Dictionary<string,object>` | Extensible properties |

**Hierarchy (flat grid model):** Universe → Galaxy → SolarSystem → CelestialBody. These are metadata groupings, not nested coordinate spaces. All addresses live in the single universal grid.

**Region shapes:**
- `AabbRegionShape` — axis-aligned bounding box in segment coordinates.
- `SphereRegionShape` — spherical region (used for planets/celestial bodies). The sphere is defined by a centre address + radius in segments.

---

## SegmentWorld

Runtime world container for one dungeon session. Wraps `DensityMap` + `CharacterEntity` (player) + wall collision.

**Key responsibilities:**
- Builds a distance-to-wall field (`BuildDistanceField`) for fast wall proximity checks.
- `MoveWithSlide(dx, dy)` — moves the player with wall sliding (tile-based circle collision).
- `SwapMap(newMap)` — replaces the density map and rebuilds the distance field (used on level change).
- `SetNeighborMap(dx, dy, map)` — registers adjacent segment maps for cross-segment edge collision sampling.
- `EntityCollisionCallback` — injectable delegate called after wall collision to handle entity vs entity.
- `LastCollisionSpeedMultiplier` and `LastCollisionScaleMultiplier` — output of entity collision (read by renderer).

---

## CollisionService

Static circle-vs-circle collision resolver.

**Player ↔ Monster** (strength-based):
- If player `Strength` > monster `Strength`: player pushes through, monster displaced.
- If player `Strength` ≤ monster `Strength`: monster pushes player back.

**Player ↔ Corpse:**

| Stack height | Effect |
|---|---|
| 1 | Speed × `CorpseSpeedBump = 0.4`, scale × `CorpsePlayerScaleBoost = 1.15` |
| 2 | Blocked — player cannot pass |

- `CorpseCollisionRadius = 0.35` tiles.

**Monster ↔ Monster:** Soft separation (mutual push-apart).
**Monster ↔ Corpse:** Monsters are blocked by corpse stacks ≥ 2.

---

## AStarPathfinder

Grid-based A* on voxel geometry. Used by `MonsterAI` for chase/wander/return pathfinding.

- 4-directional movement (no diagonals).
- Operates on a single Z-level (`absZ`).
- `MaxExpansions = 2000` — search aborted if exceeded (path returns null).
- Walkable = tile is dug in `VoxelGeometryState`.
- `excludeStairsAndShafts` — when `true`, stair/shaft tiles are treated as walls (used for monsters so they don't pathfind through level transitions).
- `isExtraBlocked` callback — allows corpse stacks to be treated as obstacles.

---

## Data Flow: Player Movement

```
InputState (frame)
  → CharacterMovement.Step(world, input, facingAngle, speed, dt)
      → SegmentWorld.MoveWithSlide(dx, dy)
          → BuildDistanceField  (wall proximity)
          → EntityCollisionCallback (monsters, corpses)
              → CollisionService.ResolvePlayerMonsterCollisions
              → CollisionService.ResolvePlayerCorpseCollisions
```

---

## Rules & Constraints

- R1: All segments in a session share the same uniform `SegmentSizeTiles`.
- R2: `IsModified` segments must be serialised before eviction; clean segments can be regenerated from `DerivedSeed`.
- R3: `MaxGeneratedSegments = 256` — older generated segments are evicted when the limit is reached.
- R4: A* search aborts at `MaxExpansions = 2000` to prevent frame spikes; monsters simply stop and wait.
- R5: Region hierarchy is metadata — no nested coordinate spaces; all addresses are in the universal grid.
- R6: `SphereRegionShape` is used exclusively for celestial bodies (planets, moons, asteroids, stations).

## Known Gaps

| Gap | Detail |
|---|---|
| Segment eviction policy | Max 256 in memory but eviction order/strategy not documented in code |
| `SegmentState.Generating` | Set in code but transitions not all visible in read files — multi-threaded generation? |
| `VoxelGeometryState` | Large class (voxel dig state per sphere) — not fully read |

## Cross-References

- [Location/Region](../../Location/Region/Region.md) — Region concept spec (design level)
- [Location/Region/Segment](../../Location/Region/Segment/Segment.md) — Segment concept spec
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `GameSession` owns `SpatialManager`
- [CoreGameEngine/Monsters](../Monsters/Monsters.md) — `AStarPathfinder` used by `MonsterAI`
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — `SegmentWorld` owner
- [GraphicsEngine/Rendering](../../GraphicsEngine/Rendering/Rendering.md) — reads `DensityMap`, `TileMap` for rendering
