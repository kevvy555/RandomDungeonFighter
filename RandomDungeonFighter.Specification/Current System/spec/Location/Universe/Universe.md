# Universe

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`SpatialManager` is the central orchestrator for the universe. It owns a sparse segment dictionary,
a region tree (root regions with arbitrarily nested children), and a content-provider registry keyed
by `RegionType`. Seeds are deterministically derived from a master seed through the `SeedDeriver`
chain: master → region → segment. Segment content is generated on demand by the registered provider
for the innermost matching region type.

## Core Concepts

| Term | Definition |
|------|------------|
| **SpatialManager** | Central owner: segment dict, region tree, provider registry, seed |
| **MasterSeed** | Root seed; all sub-seeds derived from it deterministically |
| **Sparse Segment Grid** | `Dictionary<SegmentAddress, Segment>` — only generated segments exist in memory |
| **MaxGeneratedSegments** | Configurable upper bound (default 256) for memory management |
| **SegmentSizeTiles** | Tiles per segment (default 128) — used for region tile mask computation |
| **Root Regions** | Top-level regions (e.g. Galaxy); children attached via Region constructor |
| **Content Providers** | `Dictionary<RegionType, ISegmentContentProvider>` — one per terrain type |
| **ResolveRegions** | Returns region stack for a SegmentAddress: innermost-first, at most one region per depth |
| **FindAllSphereRegions** | Recursive traversal collecting all regions with SphereRegionShape |

## SeedDeriver

Deterministic seed chain (v4 req 10.1–10.4):

- `DeriveRegionSeed(parentSeed, regionId)` — `(parentSeed × 397) XOR regionId.GetHashCode()`
- `DeriveSegmentSeed(regionSeed, address)` — chains XOR of segX, segY, segZ hashes with 397 multiplier
- Any segment is independently reproducible from its address and the master seed chain.

## Region Resolution

`ResolveRegions(address)`:
- Recursively walks root regions; a segment belongs to **at most one** region at each nesting depth.
- Returns innermost-first list (most specific → least specific).
- Used to find the correct content provider (innermost matching `RegionType`).

## Data Model

### SpatialManager

| Field | Type | Default | Purpose |
|-------|------|---------|---------|
| _segments | Dict\<SegmentAddress, Segment\> | — | Sparse generated segments |
| _providers | Dict\<RegionType, ISegmentContentProvider\> | — | Content generator registry |
| _rootRegions | List\<Region\> | — | Top-level region tree |
| _masterSeed | int | — | Root seed |
| MaxGeneratedSegments | int | 256 | Memory cap |
| SegmentSizeTiles | int | 128 | Tiles per segment |
| Events | SpatialEvents | — | Event hub for state changes |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Only parentless regions may be added as root regions |
| 2 | A segment belongs to at most one region at each nesting depth |
| 3 | Segment content generated on demand when first accessed |
| 4 | Segment count is bounded by MaxGeneratedSegments for memory management |
| 5 | All seeds are derived deterministically — same master seed = same world |
| 6 | Content providers are keyed by RegionType — one provider per type |

## Open Questions

| # | Question |
|---|----------|
| 1 | What happens when MaxGeneratedSegments is reached — LRU eviction or error? |
| 2 | Are segment saves/loads wired to the SpatialManager or external? |

## Cross-References

- `SpatialManager.cs` — central orchestrator
- `SeedDeriver.cs` — deterministic seed chain
- docs/spec/Location/Region/Region.md — region tree structure
- docs/spec/Location/Region/Segment/Segment.md — spatial units owned by SpatialManager
- docs/spec/Location/World/World.md — CelestialBody regions with voxel state
