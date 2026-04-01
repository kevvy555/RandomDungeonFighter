# Region

**Status:** Draft
**Last Updated:** —

## Overview
A named, typed, bounded group of segment coordinates. Regions are arbitrarily nestable and form the universal grouping model.

## Core Concepts
- **Region Class:** Generic nestable spatial grouping with ID, name, type, bounds, shape, seed
- **Region Types:** Extensible classification — predefined cosmic (Galaxy, SolarSystem, CelestialBody) and terrain (Dungeon, Forest, Beach, City, Sea, Mountain, Cave, Kingdom)
- **Region Shapes:** AABB or Sphere — used for segment overlap tests and tile masking
- **Region Bounds:** Segment-coordinate bounding box
- **Nesting:** Parent/child relationships, metadata dictionary

## Behaviour
_To be populated via code analysis of `Region.cs`, `RegionType.cs`, `RegionBounds.cs`, `IRegionShape.cs`, `SphereRegionShape.cs`, `AabbRegionShape.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Universe](../Universe/Universe.md) — regions registered in spatial manager
- [Segment](Segment/Segment.md) — spatial units within regions
- [Area](../Area/Area.md) — terrain-level regions
