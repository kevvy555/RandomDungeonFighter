# World

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`CelestialBodyState` is the coordinator for all persistent voxel state for a single celestial body.
It is owned by a `Region` of type `CelestialBody` in the universe hierarchy and contains three
sub-states: `VoxelGeometryState` (subtractive carving — which voxels are open), `VoxelStructureState`
(additive placements — rooms, corridors, doors), and `VoxelMetadataState` (per-voxel annotations).
It also holds a `BodyMaterialProfile`, a `SphereDungeonLayout`, and transient lists for monsters,
corpses, and dropped items used as save/load bridges.

## Core Concepts

| Term | Definition |
|------|------------|
| **CelestialBodyState** | Coordinator: owns Geometry, Structures, Metadata, MaterialProfile, DungeonLayout |
| **VoxelGeometryState** | Sparse set of dug/shaft/stair voxel coordinates (subtractive model) |
| **VoxelStructureState** | Additive structures: rooms, corridors, doors, junctions, placed content |
| **VoxelMetadataState** | Per-voxel annotations: directions, markers, structure IDs |
| **BodyMaterialProfile** | Depth-banded material composition; controls rock/ore appearance per depth |
| **SphereDungeonLayout** | Rooms, corridors, levels, doors, entries, junctions (metadata, not rendering) |
| **Absolute tile coords** | `absX = segX × segSize + tileX`; Z = `round(zSlice × segSize)` |

## VoxelGeometryState — Key Operations

| Method | Behaviour |
|--------|-----------|
| `IsDug(x, y, z)` | Returns true if voxel is in the dug set |
| `SetDug(x, y, z)` | Marks voxel as carved open |
| `UndoDug(x, y, z)` | Reverts to solid (does not affect stairs/shafts) |
| `IsShaft / SetShaft` | Vertical shaft (player can ascend/descend) |
| `IsStairs / SetStairs` | Stair connector between dungeon levels |
| `FindFirstStairsAtZ(absZ)` | Returns (X, Y) of first stair at that Z level |

## BodyMaterialProfile — Default Earth-like Bands

Depth bands (fraction of sphere radius, 0 = surface, 1 = centre):

| Band | Material | Ore Veins |
|------|----------|-----------|
| 0–5% | mat_dirt | mat_gravel, mat_clay |
| 5–20% | mat_sandstone | mat_coal, mat_copper_ore |
| 20–50% | mat_limestone | mat_iron_ore, mat_copper_ore |
| 50–80% | mat_granite | mat_iron_ore, mat_gold_ore, mat_basalt |
| 80–100% | mat_basalt | mat_obsidian_ore, mat_gold_ore |
| Default | mat_granite | (no band match) |

Vein entries use a Worley-noise-like clump algorithm: 3×3×3 cell neighbourhood check, inverse-power radius distribution, rarity scaling.

## Transient Lists (Save/Load Bridges)

| List | Purpose |
|------|---------|
| Monsters | Bridge between MonsterService and save/load |
| Corpses | Bridge for corpse entities |
| DroppedItems | Bridge for dropped item entities |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Voxel coordinates are absolute tile positions (not segment-relative) |
| 2 | CelestialBodyState owns all three sub-states — no sub-state exists standalone |
| 3 | MaterialProfile is null until assigned during dungeon generation |
| 4 | DungeonLayout is set by SphereDungeonGenerator after generation |
| 5 | Transient lists are populated before save and consumed on load |
| 6 | UndoDug does not affect shaft or stair sets |

## Open Questions

| # | Question |
|---|----------|
| 1 | VoxelStructureState and VoxelMetadataState full APIs not read — what does each store? |
| 2 | Is CelestialBodyState serialised directly or through a wrapper? |

## Cross-References

- `CelestialBodyState.cs` — coordinator implementation
- `VoxelGeometryState.cs` — dug/shaft/stair sets
- `BodyMaterialProfile.cs` — depth-banded material definition
- `SphereDungeonLayout.cs` — layout metadata
- docs/spec/Location/Universe/Universe.md — SpatialManager owns the region containing this body
- docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md — populates DungeonLayout
- docs/spec/Location/Mining/Mining.md — mining modifies VoxelGeometryState
