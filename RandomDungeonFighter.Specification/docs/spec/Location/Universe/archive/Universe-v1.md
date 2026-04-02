# Universe

**Status:** Draft
**Last Updated:** —

## Overview
The top-level spatial container. Owns the sparse segment dictionary, the region tree, content-provider registry, and manages segment lifecycle.

## Core Concepts
- **Spatial Manager:** Central orchestrator — owns segments, regions, providers
- **Master Seed:** Deterministic seed for all procedural generation
- **Sparse Segment Grid:** Only segments that have been generated/loaded exist in memory
- **Max Generated Segments:** Configurable upper bound (default 256) for memory management
- **Content Providers:** Registered per `RegionType`, generate segment content on demand

## Behaviour
_To be populated via code analysis of `SpatialManager.cs`, `SeedDeriver.cs`, `ISegmentContentProvider.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [World](../World/World.md) — celestial bodies within the universe
- [Region](../Region/Region.md) — spatial groupings
