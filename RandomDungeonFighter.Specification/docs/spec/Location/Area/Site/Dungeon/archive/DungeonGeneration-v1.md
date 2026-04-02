# Dungeon Generation

**Status:** Draft
**Last Updated:** —

## Overview
Procedural generation of dungeon complexes within celestial bodies. Uses sphere-based generation with rooms, corridors, stairs, and density variation across depth levels.

## Core Concepts
- **Sphere Dungeon Generator:** Main generator for spherical dungeon layouts
- **Room Generation:** Procedural room shapes and sizes
- **Corridor Generation:** Connecting rooms with passageways
- **Stair Generation:** Vertical connections between depth levels
- **Density Generation:** Material density variation across the dungeon
- **Placement Grid:** Spatial allocation for room/corridor placement
- **Segment Allocation:** Mapping dungeon features to segment coordinates
- **Multiple Depth Levels:** Lazily generated layers (deeper = harder)

## Behaviour
_To be populated via code analysis of `SphereDungeonGenerator.cs`, `DungeonLevelGenerator.cs`, `RoomShapeGenerator.cs`, `StairGenerator.cs`, `DungeonDensityGenerator.cs`, `PlacementGrid.cs`, `SegmentAllocation.cs`, `SphereDungeonLayout.cs`, `DungeonLayout.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [World](../../../World/World.md) — dungeons exist on celestial bodies
- [Segment](../../../Region/Segment/Segment.md) — dungeons are carved into segments
- [Spawning](../../../../Actor/Agent/Spawning/Spawning.md) — monsters spawn in dungeon rooms
- [Mining](../../../Mining/Mining.md) — players mine dungeon walls
