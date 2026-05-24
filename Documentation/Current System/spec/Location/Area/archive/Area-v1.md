# Area

**Status:** Draft
**Last Updated:** —

## Overview
Terrain-level regions: Forest, Beach, Mountain, City, Sea, Cave, Kingdom, etc. Each area type has a content provider that generates segment content.

## Core Concepts
- **Content Providers:** Per-RegionType generators (`ISegmentContentProvider`)
  - `DungeonContentProvider` — dungeon terrain
  - `RockContentProvider` — underground rock
  - `SpaceContentProvider` — open space / void
- **Terrain Types:** Defined via `RegionType` extensible classification

## Behaviour
_To be populated via code analysis of `ISegmentContentProvider.cs`, `DungeonContentProvider.cs`, `RockContentProvider.cs`, `SpaceContentProvider.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Region](../Region/Region.md) — areas are regions with terrain types
- [Site/Dungeon](Site/Dungeon/DungeonGeneration.md) — dungeons are sites within areas
