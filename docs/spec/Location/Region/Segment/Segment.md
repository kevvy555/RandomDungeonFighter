# Segment

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

A segment is the fundamental spatial unit of the universe — a fixed-size voxel grid tile in the
universal sparse 3D grid. `SegmentContent` holds all gameplay-ready data for a segment: density
map, tile map, tile layers, the `SegmentWorld` simulation container, per-layer maps for multi-level
dungeons, and variant/flag arrays. `SegmentWorld` owns the active `DensityMap`, the distance field,
the player `CharacterEntity`, and supports cross-segment neighbour collision.

## Core Concepts

| Term | Definition |
|------|------------|
| **SegmentAddress** | 3D integer coordinate (segX, segY, segZ) |
| **SegmentSizeTiles** | Configurable tile count per segment (default 128) |
| **SegmentContent** | All generated data for one segment: maps, world, layers, variants |
| **SegmentWorld** | Runtime simulation: DensityMap, distance field, player, entity collision callback |
| **DensityMap** | Per-tile density values (solid vs open) — drives collision |
| **TileMap** | Visual tile assignments for rendering |
| **TileLayer** | Multi-layer tile storage |
| **LevelMaps / LevelTileMaps** | Per-dungeon-level density and tile maps (lazily generated) |
| **ExposedLayerDepth** | Topmost exposed layer index at each (X, Y) |
| **Distance Field** | Precomputed wall distances for smooth circular collision |
| **NeighborMaps** | Cross-segment DensityMaps for edge collision (keyed by (dx, dy)) |
| **EntityCollisionCallback** | Optional delegate: called after wall collision for monster/corpse resolution |

## SegmentWorld

| Feature | Detail |
|---------|--------|
| `DensityMap` | Active density layer for collision |
| `Player` | `CharacterEntity` owning position + collision radius |
| `GetDistanceToWall(x, y)` | Bilinear sample of precomputed distance field |
| `IsWalkable(x, y)` | Tile check + distance field; rejects wall tiles directly |
| `SwapMap(newMap)` | Replaces density map and rebuilds distance field |
| `SetNeighborMap(dx, dy, map)` | Cross-segment collision at (±1, 0) and (0, ±1) edges |
| `EntityCollisionCallback` | Optional callback for monster/corpse push resolution |
| `LastCollisionSpeedMultiplier` | 1.0 = normal; reduced when player crosses corpse |
| `LastCollisionScaleMultiplier` | 1.0 = normal; enlarged when player on corpse |

## SegmentContent Fields

| Field | Purpose |
|-------|---------|
| Map | Primary DensityMap (active layer, copied) |
| TileMap | Primary TileMap (active layer, copied) |
| TileLayer | Multi-layer tile storage |
| World | SegmentWorld simulation container |
| LevelMaps | Per-layer DensityMap array (lazily populated) |
| LevelTileMaps | Per-layer TileMap array (lazily populated) |
| GeneratedLayers | Bool array: which layers have been generated |
| TotalLayers | Total dungeon depth layers |
| ExposedLayerDepth | int[][] topmost exposed layer per (X, Y) |
| LayerTileVariants | int[] tile variant per layer (-1 = unassigned) |
| LayerHasMap | bool[] whether layer has unique map or is solid rock |
| BaseSeed | Seed for per-layer derivation |
| Config | SessionConfig (null for non-session content) |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Segment size is uniform across the entire universe |
| 2 | LevelMaps and LevelTileMaps are lazily generated — not all layers exist at load |
| 3 | Distance field is rebuilt whenever the density map changes (SwapMap or RebuildDistanceField) |
| 4 | IsWalkable checks tile AND distance field — avoids wall clipping near boundaries |
| 5 | Neighbour maps must be set externally (by the traversal system) before edge collision is accurate |
| 6 | EntityCollisionCallback is optional — without it, only wall collision is resolved |

## Open Questions

| # | Question |
|---|----------|
| 1 | `SegmentState` lifecycle enum not found in this read — what are the valid states? |
| 2 | How is segment eviction from SpatialManager triggered when MaxGeneratedSegments is hit? |

## Cross-References

- `SegmentWorld.cs` — simulation container
- `SegmentContent.cs` — generated segment data
- docs/spec/Location/Region/Region.md — segments belong to regions
- docs/spec/Location/World/World.md — voxel state stored per CelestialBody
- docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md — dungeons carved into segments
