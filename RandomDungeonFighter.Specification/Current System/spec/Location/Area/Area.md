# Area

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Areas are terrain-level regions with a registered `ISegmentContentProvider`. When a segment in
an area's bounds is accessed for the first time, the `SpatialManager` calls the appropriate
provider to generate `SegmentContent`. Three providers exist in the codebase: `DungeonContentProvider`
(dungeon terrain with rooms/corridors), `RockContentProvider` (solid underground rock), and
`SpaceContentProvider` (void/open space).

## Core Concepts

| Term | Definition |
|------|------------|
| **ISegmentContentProvider** | Interface: `GenerateContent(SegmentAddress, seed, config)` → `SegmentContent` |
| **DungeonContentProvider** | Generates dungeon terrain — applies Z-slice rendering of carved voxels |
| **RockContentProvider** | Generates solid rock terrain — all tiles solid |
| **SpaceContentProvider** | Generates void/open space — all tiles open |
| **RegionType** | The content provider is registered per `RegionType` in `SpatialManager` |

## Content Providers

| Provider | RegionType | Output |
|----------|-----------|--------|
| DungeonContentProvider | Dungeon | Multi-layer dungeon segment with rooms, corridors, depth levels |
| RockContentProvider | (cave/underground) | Solid rock DensityMap + TileMap |
| SpaceContentProvider | (space/void) | Open DensityMap + TileMap |

Note: two copies of `DungeonContentProvider` exist — `Dungeon/` and `Providers/`. The active one
used by `SpatialManager` registration is unclear from file search alone.

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | One content provider per `RegionType` registered in `SpatialManager` |
| 2 | Content generation is lazy — triggered on first segment access |
| 3 | Provider receives a segment address and seed; output is deterministic for the same seed |
| 4 | Areas are `Region` objects with terrain-type `RegionType` values |

## Open Questions

| # | Question |
|---|----------|
| 1 | Two `DungeonContentProvider.cs` files exist — which is the active one? |
| 2 | What does `RockContentProvider` actually fill — all solid, random density, or profile-based? |
| 3 | Are Forest, Beach, City etc. terrain types wired to providers yet or planned? |

## Cross-References

- `DungeonContentProvider.cs` — dungeon segment generator
- `RockContentProvider.cs` — solid rock generator
- `SpaceContentProvider.cs` — void generator
- `ISegmentContentProvider.cs` — provider interface
- docs/spec/Location/Region/Region.md — areas are regions with terrain RegionType
- docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md — dungeon generation detail
- docs/spec/Location/Universe/Universe.md — SpatialManager registers providers
