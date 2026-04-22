# Monsters

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The monster system manages all AI creatures in the dungeon. It spans species definitions (`MonsterConfig`), runtime instances (`MonsterInstance`), an AI state machine (`MonsterAI`), a budget-based spawner (`MonsterSpawner`), a top-level orchestrator (`MonsterService`), and procedural weapon generation (`MonsterWeaponGenerator`).

## Components

### MonsterConfig (Species Definition)

Immutable `record` — one per species. All `MonsterInstance`s of the same species share the same config.

| Field | Type | Default | Notes |
|---|---|---|---|
| `SpeciesId` | `string` | required | e.g. `"orc"` |
| `DisplayName` | `string` | required | Shown in HUD |
| `BaseHealth` | `double` | required | |
| `HealthRegenPerSecond` | `float` | 0 | |
| `SpeedTilesPerSecond` | `float` | 3 | |
| `BaseDamage` | `double` | 10 | |
| `AttackCooldown` | `float` | 1.0s | |
| `AttackRange` | `float` | 1.5 tiles | Centre-to-centre |
| `VisionRange` | `float` | 20 tiles | |
| `VisionArcDegrees` | `float` | 120° | Total cone angle |
| `BodyMaterialId` | `string` | — | Surface hardness on hit |

---

### MonsterInstance

Extends `Character` — inherits identity, health, equipment, and `IDamageable`. Adds monster-specific fields:

| Field | Notes |
|---|---|
| `SpeciesId` | Links back to `MonsterConfig` |
| `State` | `MonsterState.Alive / Dead` |
| `Behavior` | Current `AiBehavior` |
| `Tier` | Current `SimulationTier` |
| `DepthLevel` | Which dungeon Z-level this monster is on |
| `X, Y` | World tile position |
| `FacingAngle` | Radians, for rendering |
| `WalkCyclePhase` | Per-instance animation phase |

---

### MonsterAI (State Machine)

Pure static class. Call `UpdateDecisions` at a throttled rate (~10 Hz) for perception + state transitions, and `UpdateMovement` every frame for smooth movement.

**AI Behaviour states:**

```
Idle → Wander → Chase → Attack
                  ↓              ↓
               Search      CombatRecovery
                  ↓
               Return
```

| State | Trigger to enter | Behaviour |
|---|---|---|
| `Idle` | Default / between decisions | Stationary |
| `Wander` | Random timer expires | Moves to random point in home room |
| `Chase` | Player enters vision cone | Pathfinds toward player (A*) |
| `Attack` | In attack range | Swings weapon; costs `AttackStaminaCost = 10` stamina |
| `CombatRecovery` | Stamina < 10% max | Retreats `CombatRetreatDistance = 5` tiles; waits until 75% stamina |
| `Search` | Lost sight of player for `ChaseTimeout = 10s` | Moves to last-known position; lasts `SearchDuration = 20s` |
| `Return` | Search expires | Pathfinds back to origin room |

**Vision:** `CanSee()` checks range (`VisionRange` tiles) + arc (`VisionArcDegrees` cone) + LOS through voxel geometry. Only checks same depth level.

**Pathfinding:** Uses `AStarPathfinder`. Repath interval: `RepathInterval = 0.5s`. Waypoint reached threshold: `0.15 × 0.15` tiles². Wander interval: `WanderInterval = 3s`.

**Stamina drain:**
- Movement: `MovementStaminaDrain = 6` /sec
- Attack: `AttackStaminaCost = 10` per swing

**Knockback:** `KnockbackDistance = 0.3` tiles applied to target on hit.
**Turn speed:** `TurnSpeedRadiansPerSec = 8` rad/s — smooth facing interpolation.

---

### Simulation Tiers

Distance-based CPU throttling — assigned per-monster by `MonsterService` each tick.

| Tier | Distance from player | Behaviour |
|---|---|---|
| `Full` | ≤ 50 tiles | Full AI, animation, pathfinding |
| `Reduced` | 50–80 tiles | Less frequent updates |
| `Dormant` | > 80 tiles | No AI; `UpdateDecisions` returns immediately |

---

### MonsterService (Orchestrator)

Top-level manager owned by the dungeon game scene.

**Responsibilities:**
- Maintains `_monsters` list and `_corpses` list.
- Assigns `SimulationTier` per-monster each tick based on player distance.
- Throttles AI decisions to **10 Hz** via `_aiAccumulator` + `AiUpdateInterval = 0.1s`.
- Transitions `Alive → Dead` monsters to `CorpseEntity`.
- Manages corpse stacking grid: max 3 corpses per tile per depth level (spec 2.17).
- Manages `_bloodSplatters` — visual markers from combat hits.
- Exposes `DroppedItems` — items dropped when monsters die (weapons, loot).

**Constructor parameters:**

```csharp
MonsterService(
    IReadOnlyList<MonsterConfig> species,
    IDefinitionStore defs,
    int seed,
    ItemStorageService? itemStorage,
    int maxMonstersPerRoom = 10,
    int maxMonstersPerCorridor = 3,
    int baseBudget = MonsterBudget.BaseBudget,
    int maxPerLevelOverride = 0)
```

---

### MonsterSpawner (Budget System)

Spawns monsters for a dungeon level using a two-phase budget algorithm.

**Phase 1:** Allocate desired counts per room (0–`maxMonstersPerRoom`) and corridor (0–`maxMonstersPerCorridor`).
**Phase 2:** Fill allocations by picking species randomly until `budget` is exhausted.

Budget per level = `MonsterBudget.ComputeLevelBudget(depthLevel, rng, baseBudget)`.

Uses `MonsterWeaponGenerator` if `ItemStorageService` is available — monsters without a weapon generator are spawned unarmed.

---

### MonsterBudget

Static class with budget formula and cost calculation.

**Budget formula:**
```
baseLine = BaseBudget(500) + (depthLevel × BudgetPerLevel(100))
budget   = Random[baseLine .. baseLine × 2.5]
budget   = Min(budget, MaxBudgetCap(100_000))
```

**Monster cost formula:**
```
cost = Health + BaseDamage + SpeedTilesPerSecond + Strength + Dexterity + Intelligence
```

---

### MonsterWeaponGenerator

Procedurally generates a two-part weapon (structural root + finishing part) for each monster.

**Structural parts:** `struct_pole_short`, `struct_pole_long`, `struct_handle`
**Finishing parts:** `finish_blade_short`, `finish_blade_long`, `finish_axe_head`, `finish_spear_point`
**Materials:** `mat_iron`, `mat_copper`, `mat_bronze` (random), fallback: `mat_iron`

Weapon is stored in `ItemStorageService` and equipped in the monster's `MainHand` slot.

## Data Model

```
MonsterService
  ├── List<MonsterInstance> _monsters
  ├── List<CorpseEntity>    _corpses
  ├── List<DroppedItemEntity> _droppedItems
  ├── List<BloodSplatter>   _bloodSplatters
  ├── Dictionary<(x,y,depth), int> _corpseStackGrid   (max 3 per cell)
  └── MonsterSpawner
        └── MonsterWeaponGenerator

MonsterInstance : Character
  ├── MonsterConfig (species, by reference)
  ├── AiBehavior    (current state)
  ├── SimulationTier
  └── per-instance AI state (facing, walk phase, stamina, etc.)
```

## Rules & Constraints

- R1: `UpdateDecisions` short-circuits immediately for `Dormant` tier monsters.
- R2: AI decisions run at max 10 Hz; movement runs every frame.
- R3: Corpse stacking is limited to 3 per tile per depth level.
- R4: Monster weapons are deterministic — same seed produces same weapons.
- R5: Vision check only fires when monster and player are on the same depth level.
- R6: `CombatRecovery` requires stamina to drop below 10% before triggering and 75% to exit.

## Cross-References

- [Actor/Agent/AgentTypes](../../Actor/Agent/AgentTypes/AgentTypes.md) — species concept
- [Actor/Agent/AgentAI](../../Actor/Agent/AgentAI/AgentAI.md) — AI design spec
- [Actor/Combat/CoreCombat](../../Actor/Combat/CoreCombat/CoreCombat.md) — damage resolution
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `SessionConfig` monster budget parameters
- [CoreGameEngine/Spatial](../Spatial/Spatial.md) — `AStarPathfinder`, `VoxelGeometryState` for LOS
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — `MonsterService` owner
