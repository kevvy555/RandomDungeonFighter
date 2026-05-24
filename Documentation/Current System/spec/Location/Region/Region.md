# Region

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`Region` is a named, typed, bounded group of segment coordinates. Regions form an arbitrarily
nestable tree — parent/child relationships are established at construction time. Each region has
an `IRegionShape` (AABB or Sphere) for overlap testing, a `RegionBounds` bounding box, a
`RegionType` classification, a `DerivedSeed`, and a free-form metadata dictionary. `RegionType`
is an extensible named class with predefined cosmic and terrain constants.

## Core Concepts

| Term | Definition |
|------|------------|
| **Region** | Nestable spatial grouping: Id, Name, Type, Bounds, Shape, DerivedSeed, Parent, Children |
| **RegionType** | Named type class (value-semantic); predefined cosmic + terrain types |
| **RegionBounds** | Segment-coordinate bounding box |
| **IRegionShape** | AABB or Sphere — used for `Overlaps(SegmentAddress)` tests |
| **SphereRegionShape** | Spherical region (used for celestial bodies); supports FindAllSphereRegions |
| **AabbRegionShape** | Axis-aligned bounding box; default shape when none specified |
| **DerivedSeed** | `SeedDeriver.DeriveRegionSeed(parentSeed, regionId)` — deterministic from parent |
| **Metadata** | `Dictionary<string, object>` — arbitrary sub-classification and properties |

## Predefined RegionTypes

| Category | Types |
|----------|-------|
| Cosmic | Galaxy, SolarSystem, CelestialBody |
| Terrain | Dungeon, Forest, Beach, City, Sea, Mountain, Cave, Kingdom |

New types can be created with `new RegionType("CustomName")` — the engine treats all types equally.

## Data Model

| Field | Type | Purpose |
|-------|------|---------|
| Id | Guid | Unique identity |
| Name | string | Human-readable (e.g. "Milky Way") |
| Type | RegionType | Classification (Galaxy, Dungeon, etc.) |
| Bounds | RegionBounds | Segment-coord bounding box |
| Shape | IRegionShape | AABB or Sphere for overlap testing |
| DerivedSeed | int | Deterministic from parent seed |
| Parent | Region? | Null for root regions |
| Children | List\<Region\> | Nested sub-regions (added at construction) |
| Metadata | Dict\<string, object\> | Arbitrary properties |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Regions added to a parent's Children list automatically at construction |
| 2 | Root regions (Parent = null) must be added via `SpatialManager.AddRootRegion` |
| 3 | `Contains(address)` delegates to `Shape.Overlaps(address)` |
| 4 | RegionType equality is by Name string (case-sensitive, ordinal) |
| 5 | Derived seed = `(parentSeed × 397) XOR regionId.GetHashCode()` |
| 6 | A segment belongs to at most one sibling region at each nesting depth (SpatialManager.ResolveRegions) |

## Open Questions

| # | Question |
|---|----------|
| 1 | `RegionBounds` full structure not read — what coordinate space does it use (segment or tile)? |
| 2 | Are there validation rules preventing overlapping sibling regions? |

## Cross-References

- `Region.cs` — region implementation
- `RegionType.cs` — type definitions
- `SpatialManager.cs` — owns region tree, resolves regions per address
- docs/spec/Location/Universe/Universe.md — SpatialManager orchestrates regions
- docs/spec/Location/Region/Segment/Segment.md — segments that belong to regions
- docs/spec/Location/Area/Area.md — terrain-type regions (Dungeon, Forest, etc.)
