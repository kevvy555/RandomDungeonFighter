# Dungeon Generation (GameFlow)

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`DungeonGenerationScene` is the pre-dungeon configuration screen in the Graphics Engine. Players
configure dungeon generation parameters via sliders and text fields, select presets, and trigger
generation. The scene uses `GenerationController` to validate and hold parameter state, then
builds a `SessionConfig` passed to `SphereDungeonGenerator`. Region names (Galaxy, Solar System,
Celestial Body, Dungeon) are also entered on this screen.

## Core Concepts

| Term | Definition |
|------|------------|
| **DungeonGenerationScene** | Nez scene: sliders, text fields, preset selector, generate button |
| **GenerationController** | Parameter state + validation; holds all configurable dungeon gen values |
| **DungeonGenerationPreset** | Named snapshot of all GenerationController settings; save/load |
| **SessionConfig** | Output handed to `SphereDungeonGenerator.Generate` |
| **SettingCount** | 7 — number of discrete setting pages in the controller |

## Configurable Parameters (from DungeonGenerationPreset)

| Group | Parameters |
|-------|-----------|
| Spatial | SegmentSizeIndex, MinPlanetSize, MaxPlanetSize |
| Rooms | RoomCount, MinRoomCount, MinRoomSize, MaxRoomSize, MinRoomSpacing, MaxRoomSpacing |
| Room Shapes | EnableCircles, EnableSquares, EnableRectangles, EnablePolygons, MinPolygonVertices, MaxPolygonVertices |
| Corridors | MinCorridorLength, MaxCorridorLength, MinCorridorWidth, MaxCorridorWidth |
| Passages | MinPassageWidth, MaxPassageWidth |
| Junctions | JunctionRoomChancePercent, CrossJunctionPercent, TJunctionPercent, RightTurnPercent, LeftTurnPercent, DeadEndPercent |
| Doors | MinDoorsPerCorridor, MaxDoorsPerCorridor, MinDoorsPerRoom, MaxDoorsPerRoom, MinDoorWidth, MaxDoorWidth, MinimumDoorSpacing |
| Levels | MinDungeonLevels, MaxDungeonLevels, MinLevelSpacing, MaxLevelSpacing |
| Dungeons | MinDungeonCount, MaxDungeonCount |
| Level range | MinLevel, MaxLevel |
| Segments | MinSegments, MaxSegments, AllSegments, RandomSegments |
| Placement | MinimumStructureSpacing, MaxPlacementAttempts, DungeonSeed, StairChancePercent |
| Monsters | MonsterBaseBudget, MaxMonstersPerRoom, MaxMonstersPerCorridor, MonsterMaxPerLevel |
| Region Names | GalaxyName, SolarSystemName, CelestialBodyName, DungeonName |

## GenerationController Validation Bounds

| Parameter | Min | Max |
|-----------|-----|-----|
| RoomCount | 1 | 1000 |
| RoomSize | 1 | 1000 |
| PassageWidth | 1 | 20 |
| RoomSpacing | 1 | 1000 |
| DungeonLevels | 1 | 100 |
| LevelSpacing | 1 | 50 |
| CorridorLength | 1 | 1000 |
| CorridorWidth | 1 | 20 |
| DoorWidth | 1 | 10 |
| PolygonVertices | 3 | 32 |
| StructureSpacing | 0 | 100 |
| PlacementAttempts | 1 | 100 |
| MonsterBaseBudget | 1 | 100,000 |
| MaxMonstersPerRoom | 1 | 200 |
| MaxMonstersPerCorridor | 1 | 50 |
| MonsterMaxPerLevel | 1 | 2000 |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | DungeonSeed = 0 causes the generator to use its own fallback seed |
| 2 | Preset is a plain snapshot — no versioning or migration logic observed |
| 3 | AllSegments = true overrides MinSegments/MaxSegments |
| 4 | SettingCount = 7 (number of UI pages in GenerationController) |

## Open Questions

| # | Question |
|---|----------|
| 1 | How are presets saved/loaded — file, in-memory, or serialised JSON? |
| 2 | Is there a "random seed" button or does it always require manual seed entry? |
| 3 | `_onExplore3D` callback — is there a 3D exploration mode beyond the dungeon game? |

## Cross-References

- `DungeonGenerationScene.cs` — Nez scene UI
- `GenerationController.cs` — parameter state and validation
- `DungeonGenerationPreset.cs` — preset record
- docs/spec/Location/Area/Site/Dungeon/DungeonGeneration.md — generation mechanics this UI configures
- docs/spec/Actor/Agent/Spawning/Spawning.md — monster budget/counts set on this screen
