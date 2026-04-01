# Agent Types

**Status:** Draft
**Last Updated:** —

## Overview
Agents are AI-driven entities: creatures, animals, NPC people. Each agent has a species identity, configuration, and simulation tier.

## Core Concepts
- **Species:** Identified by `SpeciesId`, configured via `MonsterConfig`
- **Simulation Tiers:** Dormant → Reduced → Full (distance-based activation)
- **Budget System:** Controls how many agents spawn per level based on difficulty

## Behaviour
_To be populated via code analysis of `MonsterInstance.cs`, `MonsterConfig.cs`, `MonsterBudget.cs`, `MonsterWeaponGenerator.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Agent AI](../AgentAI/AgentAI.md) — AI state machine
- [Spawning](../Spawning/Spawning.md) — spawn mechanics
- [Combat](../../Combat/CoreCombat/CoreCombat.md) — combat participation
