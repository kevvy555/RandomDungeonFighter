# Lifeforce

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Lifeforce is a character's magical energy pool. It is drained to sustain magic-dependent item joints
(passive drain per tick) and to pay reinforcement costs during combat impacts. It regenerates over time
via `RegenPerSecond`. When depleted, magic-dependent item structures collapse immediately.
`LifeforceService` provides deterministic drain and regen operations on `CharacterInstance`.

## Core Concepts

| Term | Definition |
|------|------------|
| **LifeforceCurrent** | Current magical energy (0..LifeforceMax) on CharacterInstance |
| **LifeforceMax** | Maximum pool size |
| **LifeforceRegenPerSecond** | Regen rate; applied via `LifeforceService.Regenerate` each tick |
| **Drain** | Deterministic subtraction: `min(current, amount)` — cannot go below 0 |
| **Depleted** | `LifeforceCurrent <= 0` — triggers magic collapse on dependent items |
| **Regenerate** | `min(max, current + regenPerSecond × deltaSeconds)` — capped at max |

## Behaviour

### Drain (`LifeforceService.Drain`)
- Input: `amount` (clamped to >= 0).
- `drained = min(LifeforceCurrent, amount)`.
- `LifeforceCurrent -= drained`.
- Returns `LifeforceDrainResult(Drained, Remaining, Depleted)`.
- `Depleted = Remaining <= 0`.

### Regeneration (`LifeforceService.Regenerate`)
- Input: `deltaSeconds` (clamped to >= 0).
- `regen = max(0, LifeforceRegenPerSecond) × deltaSeconds`.
- `LifeforceCurrent = min(LifeforceMax, current + regen)`.
- Returns `LifeforceRegenResult(Regenerated, Current)`.

### Passive Drain (via MagicCollapseService)
- Rate: `min(basePerMinute, basePerMinute × min(1, 0.10 × jointCount))` per minute.
- Resting reduces drain by 25%.
- Depletion causes magic-dependent joint collapse (see CombatMagic spec).

### Reinforcement Drain (via MagicFlowSolver / MagicalReinforcementService)
- Each joint reinforcement costs `provided × ReinforcementLifeforceCostPerStress / efficiency`.
- Efficiency = `1 + conductivity × 0.75 + affinity × 0.25`.

## Data Model

### CharacterInstance (Lifeforce fields)

| Field | Type | Purpose |
|-------|------|---------|
| LifeforceCurrent | double | Current pool value |
| LifeforceMax | double | Maximum pool size |
| LifeforceRegenPerSecond | double | Regen rate per second |

### LifeforceDrainResult

| Field | Type | Purpose |
|-------|------|---------|
| Drained | double | Amount actually drained |
| Remaining | double | Pool after drain |
| Depleted | bool | True if Remaining <= 0 |

### LifeforceRegenResult

| Field | Type | Purpose |
|-------|------|---------|
| Regenerated | double | Amount gained this tick |
| Current | double | Pool after regen |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Drain never goes below 0 — `drained = min(current, amount)` |
| 2 | Regen never exceeds LifeforceMax |
| 3 | Depletion (Remaining <= 0) triggers immediate magic collapse with no grace period |
| 4 | `LifeforceService` operates on `CharacterInstance` — it does not know about `MonsterInstance` or `Character` model |
| 5 | Regen rate is clamped to >= 0 in Regenerate — negative regen values are ignored |

## Open Questions

| # | Question |
|---|----------|
| 1 | No Essence extraction / lifeforce regeneration from materials observed in these files — is that implemented elsewhere? |
| 2 | `CharacterInstance` vs `Character` model: lifeforce lives on `CharacterInstance` (effects layer) — how does it sync to the game model? |
| 3 | Lifeforce for player characters — where is it initialised and what are the default values? |

## Cross-References

- `LifeforceService.cs` — drain and regen operations
- `LifeforceModels.cs` — result record types
- `MagicCollapseService.cs` — passive drain and depletion collapse
- `MagicalReinforcementService.cs` — reinforcement lifeforce cost
- `MagicFlowSolver.cs` — deficit-based drain during swings
- docs/spec/Actor/Combat/Magic/CombatMagic.md — lifeforce consumed by magic in combat
- docs/spec/Magic/MagicSystem/MagicSystem.md — foundational magic model
