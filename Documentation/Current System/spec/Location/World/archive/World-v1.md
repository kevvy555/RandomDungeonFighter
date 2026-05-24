# World

**Status:** Draft
**Last Updated:** —

## Overview
A celestial body — planet, asteroid, moon, station, etc. Owns all persistent voxel state and dungeon layout for a single body.

## Core Concepts
- **CelestialBodyState:** Coordinator for voxel geometry, structures, metadata
- **Voxel Geometry:** Subtractive carving — which voxels have been opened
- **Voxel Structures:** Additive — rooms, corridors, doors, placed content
- **Voxel Metadata:** Per-voxel annotations — directions, markers, structure IDs
- **Material Profile:** Controls what rock, ore, and soft ground appear at different depths
- **Dungeon Layout:** Metadata for room/corridor placement, used by spawner

## Behaviour
_To be populated via code analysis of `CelestialBodyState.cs`, `VoxelGeometryState.cs`, `VoxelStructureState.cs`, `VoxelMetadataState.cs`, `BodyMaterialProfile.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Universe](../Universe/Universe.md) — worlds exist in the universe
- [Region](../Region/Region.md) — regions on this world
- [Mining](../Mining/Mining.md) — mining voxels on this world
