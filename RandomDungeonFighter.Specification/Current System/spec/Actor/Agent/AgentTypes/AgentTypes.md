# Agent Types

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Agent types (species) are defined by `MonsterConfig` records. Each species has a unique `SpeciesId`,
display name, and a full set of data-driven parameters covering health, movement, combat, vision, loot,
spawn rules, stat scaling, stamina, sprites, and collision. Individual monsters (`MonsterInstance`)
reference their species config at runtime and have stats rolled from it at spawn time.

## MonsterConfig — Full Property Reference

`MonsterConfig` is a C# `sealed record` (positional). All parameters have defaults except `SpeciesId`, `DisplayName`, and `BaseHealth`.

| Property | Type | Default | Purpose |
|----------|------|---------|---------|
| SpeciesId | string | (required) | Unique species key e.g. `orc` |
| DisplayName | string | (required) | HUD/floating text label |
| BaseHealth | double | (required) | Base max health |
| HealthRegenPerSecond | float | 0 | Health regen (0 = none) |
| SpeedTilesPerSecond | float | 3.0 | Movement speed |
| BaseDamage | double | 10.0 | Melee damage per hit |
| AttackCooldown | float | 1.0 s | Seconds between attacks |
| AttackRange | float | 1.5 tiles | Melee reach (centre-to-centre) |
| VisionRange | float | 20 tiles | Maximum sight distance |
| VisionArcDegrees | float | 120 degrees | Forward vision cone |
| BodyMaterialId | string | mat_flesh | Surface hardness material when hit |
| LootMaterialId | string | mat_meat | Material dropped on death |
| LootCount | int | 1 | Number of loot items dropped |
| MinDepthLevel | int | 0 | Minimum dungeon depth to spawn |
| MaxPerLevel | int | 20 | Max alive instances per depth level |
| SpawnChance | float | 0.9 | Base probability when spawn check triggers |
| BaseStatMin | int | 1 | Min base stat at depth 0 (spec 2.5.1) |
| BaseStatMax | int | 5 | Max base stat at depth 0 |
| StatScalePerLevel | float | 0.5 | Extra stat points per depth level |
| BaseStamina | double | 100.0 | Max stamina |
| StaminaRegenPerSecond | double | 5.0 | Stamina regen rate |
| SpritePrefix | string | Sprites/Orc | Living body-part sprite path prefix |
| DeadSpritePath | string | Sprites/DeadOrc | Corpse sprite path |
| CollisionRadius | float | 0.4 tiles | Circle collision radius |

## Stat Scaling at Spawn

Each monster gets Strength, Dexterity, and Intelligence rolled independently at spawn (spec 2.5.1).

- scaledMin = BaseStatMin + floor(depthLevel * StatScalePerLevel)
- scaledMax = max(scaledMin, BaseStatMax + floor(depthLevel * StatScalePerLevel))
- Each stat rolled: rng in [scaledMin, scaledMax] inclusive
- Health randomised independently: 50 + rng(0..100) — not depth-scaled (spec 2.3.3)

## Budget System

`MonsterBudget` controls how many monsters spawn per level (spec 2.6–2.7).

| Constant | Value | Purpose |
|----------|-------|---------|
| BaseBudget | 500 | Minimum budget at depth 0 (fits ~3–6 orcs) |
| BudgetPerLevel | 100 | Additional budget per depth level |
| MaxBudgetCap | 100,000 | Absolute ceiling (spec 2.6.2) |
| Budget multiplier | 2.5 (default) | Randomises budget in [baseLine .. baseLine * 2.5] |
| Overshoot allowance | 10% | CanAfford allows up to budget * 1.1 (spec 2.7) |

**Cost formula (spec 2.7):** Health + BaseDamage + SpeedTilesPerSecond + Strength + Dexterity + Intelligence, rounded to int, minimum 1.

## Weapon Generation

`MonsterWeaponGenerator` generates and equips a random weapon at spawn via the Parts system.

- Weapon = 1 structural part + 1 finishing part connected at a Major anchor.
- Structural parts: struct_pole_short, struct_pole_long, struct_handle
- Finishing parts: finish_blade_short, finish_blade_long, finish_axe_head, finish_spear_point
- Materials: mat_iron, mat_copper, mat_bronze (falls back to mat_iron if not found)
- Material quality: randomised 50–100; assembly quality fixed at 50.
- Weapon name: '{finishDef.DisplayName} on {structDef.DisplayName}'
- Weapon is stored in `ItemStorageService` and equipped in the monster's MainHand slot.
- WeaponGen is optional — only active when `ItemStorageService` is provided to `MonsterSpawner`.

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | SpeciesId, DisplayName, and BaseHealth are required; all other config fields have defaults |
| 2 | A species will not spawn below its MinDepthLevel |
| 3 | A species will not spawn if its MaxPerLevel cap is already reached on that depth level |
| 4 | Health is randomised 50–150 regardless of depth (not scaled) |
| 5 | Stats scale with depth: +StatScalePerLevel per level for both min and max of the roll range |
| 6 | Monster placement cost = Health + BaseDamage + Speed + sum of stats (rounded, min 1) |
| 7 | Budget overshoot up to 10% is allowed (CanAfford uses budget * 1.1) |
| 8 | MonsterConfig is immutable (sealed record); individual stat variation is in MonsterInstance |

## Open Questions

| # | Question |
|---|----------|
| 1 | Only one concrete species config observed (Orc defaults). Are additional species defined elsewhere or pending? |
| 2 | SpawnChance (0.9) is stored in config but PickSpecies does not appear to use it — is it implemented? |
| 3 | No ranged-attack or magic-casting config fields exist — is this planned? |

## Cross-References

- `MonsterConfig.cs` — species definition record
- `MonsterBudget.cs` — budget formulas and cost calculation
- `MonsterWeaponGenerator.cs` — procedural weapon assignment
- `MonsterSpawner.cs` — stat rolling and spawn orchestration
- docs/spec/Actor/Agent/AgentAI/AgentAI.md — AI behaviour using config values
- docs/spec/Actor/Agent/Spawning/Spawning.md — spawn placement logic
