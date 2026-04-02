# Dungeon Game

**Status:** Draft
**Last Updated:** —

## Overview
Main gameplay scene. Handles exploration, combat, mining, item interaction, HUD rendering, and all real-time game mechanics.

## Core Concepts
- **Player Movement:** WASD movement with collision resolution
- **Combat Rendering:** Blood splatters, corpses, weapon swings
- **Mining Mode:** Underground/surface mode switching
- **HUD:** Health bar, stamina bar, max health text
- **Dropped Weapons:** Pickup/display in world
- **Depth Levels:** Vertical navigation between dungeon layers

## Behaviour
_To be populated via code analysis of `DungeonGameScene.cs`, `MonsterRenderer.cs`, `CharacterBodyRenderer.cs`, `DungeonTileTextureManager.cs`._

## Cross-References
- [Core Combat](../../Actor/Combat/CoreCombat/CoreCombat.md) — combat mechanics
- [Agent AI](../../Actor/Agent/AgentAI/AgentAI.md) — monster behaviour
- [Mining](../../Location/Mining/Mining.md) — mining mechanics
- [GameFlow overview](../README.md) — navigation map
