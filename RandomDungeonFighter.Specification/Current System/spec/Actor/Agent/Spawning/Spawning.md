# Spawning

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`MonsterSpawner` places monsters into dungeon rooms and corridors using a budget system (spec 2.6–2.8).
It allocates desired counts per room and corridor first, then fills within the computed budget — spending
monster placement cost until the budget is exhausted or all allocations are filled. The spawner is seeded
for deterministic results on the same dungeon layout.

## Core Concepts

| Term | Definition |
|------|------------|
| **Budget** | Integer point pool for a depth level; limits total monster placement cost |
| **Placement Cost** | Per-monster cost: Health + BaseDamage + Speed + Strength + Dexterity + Intelligence |
| **Room Allocation** | Random desired count 0–maxMonstersPerRoom (default 10) per room on this level |
| **Corridor Allocation** | Random desired count 0–maxMonstersPerCorridor (default 3) per corridor on this level |
| **PickSpecies** | Selects a random eligible species respecting MinDepthLevel and MaxPerLevel caps |
| **IsCorridorSpawn** | Flag set on monsters placed in corridors; affects AI wander/return behaviour |
| **OriginRoom** | The room a monster was placed in; stored as center + radius for room-bound wandering |

## Spawn Flow

1. **Count existing** alive monsters per species on this depth level.
2. **Compute budget** via `MonsterBudget.ComputeLevelBudget(depthLevel, rng, baseBudget)`.
3. **Phase 1 — Allocate:** For each room and corridor on this level, roll a desired count.
4. **Phase 2 — Fill rooms:** For each desired slot, pick a species, create monster, compute cost, check `CanAfford`, call `ResolveSurfaceHardness` + `GenerateAndEquip`, add to output.
5. **Phase 3 — Fill corridors:** Same as rooms but placement is distributed along corridor length and width; `isCorridorSpawn = true`, `originRoom = null`.
6. Return spawned list to caller (`MonsterService`).

## Budget Formulas

| Constant | Value | Notes |
|----------|-------|-------|
| BaseBudget | 500 | Minimum budget at depth 0 |
| BudgetPerLevel | 100 | Added per depth level |
| MaxBudgetCap | 100,000 | Hard ceiling (spec 2.6.2) |
| Multiplier | 2.5 (default) | Budget randomised in [baseLine .. baseLine × 2.5] |
| Overshoot | 10% | `CanAfford` allows up to budget × 1.1 (spec 2.7) |

Budget formula: `baseLine = BaseBudget + (depthLevel × BudgetPerLevel)` → random in `[baseLine, ceil(baseLine × multiplier)]`, capped at MaxBudgetCap.

## Species Selection Rules

- Species filtered by `depthLevel >= config.MinDepthLevel`.
- Species filtered by current live count < `MaxPerLevel` (or `maxPerLevelOverride` if set).
- From the eligible list, one is chosen uniformly at random.
- `SpawnChance` is present on `MonsterConfig` but **not currently applied** in `PickSpecies`.

## Monster Initialisation at Spawn

| Field | Value at Spawn |
|-------|---------------|
| State | Alive |
| Behavior | Wander |
| Tier | Dormant |
| FacingAngle | Random 0–2π |
| Health / MaxHealth | Random 50–150 (spec 2.3.3) |
| Strength / Dexterity / Intelligence | Depth-scaled random (see AgentTypes spec) |
| StaminaCurrent / StaminaMax | config.BaseStamina |
| IsCorridorSpawn | true if placed in corridor, false if in room |
| OriginRoomCenter X/Y | Room center (or monster spawn pos for corridors) |
| OriginRoomRadius | room.RadiusTiles, or 2 for corridor spawns |
| CollisionRadius | config.CollisionRadius |

After creation: `ResolveSurfaceHardness(defs)` and `WeaponGen.GenerateAndEquip(monster)` are called if a weapon generator is present.

## Data Model

| Class | Role |
|-------|------|
| `MonsterSpawner` | Orchestrates spawn for a level |
| `MonsterBudget` | Budget and cost calculation (static) |
| `MonsterWeaponGenerator` | Optional: procedural weapon assignment |
| `MonsterConfig` | Species definition (see AgentTypes spec) |
| `MonsterInstance` | Created monster with all spawn-time fields set |
| `SphereDungeonLayout.RoomInfo` | Provides CenterAbsX/Y, RadiusTiles, LevelIndex |
| `SphereDungeonLayout.CorridorInfo` | Provides StartAbsX/Y, Length, Width, Direction, LevelIndex |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | `MonsterSpawner` constructor takes a seed — same seed + same layout = deterministic spawns |
| 2 | A monster is only placed if `CanAfford(budget, spent, cost)` passes (10% overshoot allowed) |
| 3 | Room monsters get `OriginRoom` set; corridor monsters do not (originRoom = null) |
| 4 | Corridor monsters spawn at random fractional positions along corridor length and width |
| 5 | Room spread radius = `max(1, room.RadiusTiles - 1)`; corridor spread radius = 0 |
| 6 | SpawnChance config field is not yet applied in PickSpecies (open question) |
| 7 | `ItemStorageService` is optional — if absent, weapon generation is skipped |

## Open Questions

| # | Question |
|---|----------|
| 1 | `SpawnChance` on `MonsterConfig` is not used in `PickSpecies` — intentional deferral or bug? |
| 2 | No respawn logic observed — is spawning only called at level generation time? |
| 3 | `maxPerLevelOverride` uses `Math.Max(config.MaxPerLevel, override)` — should it be min or max? |

## Cross-References

- `MonsterSpawner.cs` — primary spawn orchestration
- `MonsterBudget.cs` — budget and cost formulas
- `MonsterWeaponGenerator.cs` — weapon assignment at spawn
- docs/spec/Actor/Agent/AgentTypes/AgentTypes.md — species config and stat scaling
- docs/spec/Actor/Agent/AgentAI/AgentAI.md — initial AI state (Wander/Dormant)
