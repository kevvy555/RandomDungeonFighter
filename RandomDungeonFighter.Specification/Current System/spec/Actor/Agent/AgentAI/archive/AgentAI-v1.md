# Agent AI

**Status:** Draft
**Last Updated:** —

## Overview
AI state machine that drives agent decision-making. Decisions run at 10Hz; movement updates every frame for smooth motion.

## Core Concepts
- **AI Behaviours:** Idle, Wander, Investigate, Chase, Attack, CombatRecovery, Search, Return, Dead
- **Tier Simulation:** Full (within 50 tiles), Reduced (within 80 tiles), Dormant (beyond)
- **Smooth Movement:** Interpolated position and angle (LerpAngle, TurnSpeedRadiansPerSec)

## Behaviour
_To be populated via code analysis of `MonsterAI.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Agent Types](../AgentTypes/AgentTypes.md) — species configuration
- [Spawning](../Spawning/Spawning.md) — initial state on spawn
- [Combat](../../Combat/CoreCombat/CoreCombat.md) — attack behaviour
