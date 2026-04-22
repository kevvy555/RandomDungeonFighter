# Dungeon Generation

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`SphereDungeonGenerator.Generate` carves dungeon rooms, corridors, junctions, doors, stairs, and
surface entries into a `CelestialBodyState` and produces a `SphereDungeonLayout` metadata record.
Generation is driven by a `SessionConfig` and a `SphereRegionShape`. Multiple isolated dungeons
per body are supported. Each dungeon has multiple depth levels, lazily allocated. `PlacementGrid`
prevents structure overlap using a spacing margin. All generation is deterministic given the same
seed and config.

## Core Concepts

| Term | Definition |
|------|------------|
| **SphereDungeonGenerator** | Static entry point: `Generate(sphere, config, segSize, seed)` |
| **SessionConfig** | Generation parameters: room counts, sizes, corridors, levels, dungeon counts, seed |
| **SphereDungeonLayout** | Output metadata: Levels, Rooms, Corridors, Junctions, Doors, Entries, Dungeons, AllocatedSegments |
| **CelestialBodyState** | Output voxel state: receives all `SetDug`, `SetStairs`, `SetShaft` calls |
| **PlacementGrid** | Per-level 2D spatial hash: `CanPlace` with margin; prevents overlap |
| **SegmentAllocation** | Computes which segments are eligible for dungeon content given sphere + config |
| **BoundaryMargin** | Constant = 4 tiles; minimum cross-section = margin + max(4, MaxRoomSize + 2) |
| **DungeonLevelGenerator** | Generates rooms/corridors for a single Z-level |
| **Surface Entry** | Voxel markers carved at the sphere surface entry point per dungeon |

## Generation Flow

1. Seed RNG from `config.DungeonSeed` (or fallback `seed` parameter).
2. Create `CelestialBodyState`, assign `BodyMaterialProfile.CreateDefault()`.
3. Compute segment allocation (`SegmentAllocation.Compute`).
4. Compute valid Z-slice range from sphere radius + config min/max level overrides.
5. Roll dungeon count: `rng.Next(MinDungeonCount, MaxDungeonCount + 1)`.
6. For each dungeon:
   - Compute surface entry normal (evenly distributed around sphere surface).
   - Carve surface voxels.
   - Walk Z inward from surface until cross-section radius ≥ `BoundaryMargin + MaxRoomSize + 2`.
   - Roll level count: `rng.Next(MinDungeonLevels, MaxDungeonLevels + 1)`.
   - For each level: call `DungeonLevelGenerator` to place rooms, corridors, junctions, doors, stairs.
7. Set `layout.TotalVoxelsDug = digState.DugCount`.
8. Assign `digState.DungeonLayout = layout`.

## SphereDungeonLayout — Output Records

| Record | Key Fields |
|--------|-----------|
| LevelInfo | Index, AbsZ, WorldZ, CrossSectionRadiusTiles, DungeonIndex |
| RoomInfo | LevelIndex, CenterAbsX/Y, RadiusTiles, Shape (Circle/Square/Rectangle/Polygon) |
| CorridorInfo | LevelIndex, StartAbsX/Y, Length, Width, Direction (Cardinal), DungeonIndex |
| JunctionInfo | LevelIndex, CenterAbsX/Y, Size, Type, DungeonIndex |
| DoorInfo | LevelIndex, AbsX/Y, Width, FaceDirection |
| EntryInfo | AbsX/Y/Z, DungeonIndex |
| DungeonInfo | Index, LevelCount, RoomCount |

`ResolveLevelIndex(playerAbsZ)` — finds nearest level by abs Z distance.

## PlacementGrid

- `CanPlace(minX, minY, maxX, maxY)` — checks footprint + spacing margin for any occupant.
- `CanPlace(..., excludeStructureId)` — excludes a structure's parent/siblings (for corridor-to-room connections).
- `RegisterParent(structureId, parentId)` — establishes sibling exclusion relationships.

## GenerationController Defaults

| Parameter | Default | Range |
|-----------|---------|-------|
| RoomCount | 20 | 1–1000 |
| MinRoomSize | 8 | 1–1000 |
| MaxRoomSize | 24 | 1–1000 |
| MinPassageWidth | 2 | 1–20 |
| MaxPassageWidth | 6 | 1–20 |
| MinDungeonLevels | 2 | 1–100 |
| MaxDungeonLevels | 10 | 1–100 |
| MinDungeonCount | 1 | 1+ |
| MaxDungeonCount | 1 | — |
| StairChancePercent | 15 | — |
| MonsterBaseBudget | 500 | 1–100,000 |
| MaxMonstersPerRoom | 20 | 1–200 |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Dungeons only generated within sphere Z bounds; config min/max level can further restrict |
| 2 | Level 0 starts at or near sphere surface; Z walks inward until cross-section is large enough |
| 3 | BoundaryMargin = 4 tiles; minimum usable cross-section = BoundaryMargin + MaxRoomSize + 2 |
| 4 | Generation is fully deterministic given same seed + config |
| 5 | PlacementGrid enforces minimum structure spacing (MinimumStructureSpacing) |
| 6 | SegmentAllocation determines which segments receive dungeon content |

## Open Questions

| # | Question |
|---|----------|
| 1 | `DungeonLevelGenerator` full room/corridor/junction/door logic not read — what are the exact algorithms? |
| 2 | How are stair connections between levels placed — absolute Z offset, or user-configurable? |

## Cross-References

- `SphereDungeonGenerator.cs` — main generator
- `SphereDungeonLayout.cs` — output metadata model
- `PlacementGrid.cs` — structure overlap prevention
- `GenerationController.cs` — UI-facing parameter controller
- docs/spec/Location/World/World.md — CelestialBodyState receives generated voxels
- docs/spec/Location/Region/Segment/Segment.md — segments carved by generation
- docs/spec/Actor/Agent/Spawning/Spawning.md — MonsterSpawner uses RoomInfo/CorridorInfo
- docs/spec/GameFlow/DungeonGeneration/DungeonGeneration.md — UI configuration screen
