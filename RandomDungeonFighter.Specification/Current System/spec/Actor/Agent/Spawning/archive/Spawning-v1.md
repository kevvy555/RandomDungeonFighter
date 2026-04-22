# Spawning

**Status:** Draft
**Last Updated:** —

## Overview
Controls how agents are placed into the world. Uses a budget system that scales with dungeon depth.

## Core Concepts
- **Monster Budget:** BaseBudget + BudgetPerLevel × level depth
- **Room Placement:** Agents spawn in dungeon rooms based on layout metadata
- **Initial State:** Agents spawn in Wander behaviour with staggered timers

## Behaviour
_To be populated via code analysis of `MonsterSpawner.cs`, `MonsterBudget.cs`, `MonsterService.SpawnForLevel()`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Agent Types](../AgentTypes/AgentTypes.md) — species to spawn
- [Agent AI](../AgentAI/AgentAI.md) — initial AI state
- [Dungeon Generation](../../../Location/Area/Site/Dungeon/DungeonGeneration.md) — room layout for placement
