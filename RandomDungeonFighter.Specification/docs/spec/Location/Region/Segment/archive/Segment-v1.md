# Segment

**Status:** Draft
**Last Updated:** —

## Overview
The fundamental spatial unit. A fixed-size voxel grid tile in the universal sparse 3D grid.

## Core Concepts
- **Segment Address:** 3D integer coordinate (segX, segY, segZ)
- **Segment Size:** Configurable tile count per segment (default 128)
- **Segment State:** Lifecycle state of a segment in memory
- **Segment Content:** Generated tile/voxel data for a segment
- **Density Map:** Per-tile density values (solid vs open)
- **Tile Map:** Visual tile assignments for rendering
- **Segment World:** Runtime simulation container (player, collision, entity callbacks)
- **Distance Field:** Precomputed wall distances for collision
- **Neighbour Maps:** Cross-segment collision sampling at edges

## Behaviour
_To be populated via code analysis of `Segment.cs`, `SegmentAddress.cs`, `SegmentContent.cs`, `SegmentState.cs`, `SegmentWorld.cs`, `SegmentTileBuffer.cs`, `DensityMap.cs`, `TileMap.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Region](../Region.md) — segments belong to regions
- [World](../../World/World.md) — voxel state stored per celestial body
- [Dungeon Generation](../../Area/Site/Dungeon/DungeonGeneration.md) — dungeons carved into segments
