# Rendering Contract

**Status:** Draft
**Last Updated:** —

## Overview
Conceptual boundary between CoreGameEngine (game logic) and GraphicsEngine (rendering). The goal is complete separation so the graphics engine can be swapped with minimal rework.

## Principle
CoreGameEngine defines **what** exists and **how** it behaves. GraphicsEngine decides **how** to draw it. The contract is the set of data structures and services that GraphicsEngine reads from CoreGameEngine.

## Key Data Flows

### Dungeon Game Scene
- **Actors:** `MonsterService` provides live `MonsterInstance` list (X, Y, State, Config, Behavior, SwingTimer) and `CorpseEntity` list. GraphicsEngine reads these to draw monsters and corpses.
- **Player:** `SegmentWorld.Player` (`CharacterEntity`) provides position, facing, collision. GraphicsEngine draws the player sprite.
- **Combat Feedback:** `MonsterService.BloodSplatters` provides procedural blood splatter data. GraphicsEngine renders them.
- **World:** `DensityMap`, `TileMap`, `SegmentWorld` provide terrain data. GraphicsEngine renders tiles and handles camera.
- **Dropped Items:** `CelestialBodyState.DroppedItems` provides world item positions. GraphicsEngine draws them.

### Crafting Scenes
- **Assembly Canvas:** `ItemInstance` part graph read for visual placement.
- **Part Library:** `PartLibraryStorage` provides saved parts list.
- **Processing:** `Stage1ProcessingService` results displayed by processing scene.

## Rendering Responsibilities
- All `*Renderer.cs` classes live in GraphicsEngine
- `MonsterRenderer` — draws monsters, corpses, blood splatters, health bars
- `CharacterBodyRenderer` — draws player character body
- `ItemRenderer` — draws items
- `DungeonTileTextureManager` — manages tile textures

## Rules
- CoreGameEngine must never reference MonoGame or Nez types.
- GraphicsEngine may reference CoreGameEngine types freely.
- New rendering features should add data to Core models, then read from GraphicsEngine.
