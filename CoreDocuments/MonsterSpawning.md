# Monster Spawning System

## Overview

Monsters are spawned per dungeon level using a **budget system**. When the player first enters a level, `MonsterService.SpawnForLevel()` delegates to `MonsterSpawner`, which allocates random monster counts per room and corridor, then fills them within the computed budget.

A seeded RNG ensures deterministic spawns for the same dungeon seed.

---

## Configuration Pipeline

UI sliders in `DungeonGenerationScene` ? `GenerationController` properties ? `SessionConfig` record ? `MonsterService` / `MonsterSpawner` / `MonsterBudget` at runtime.

Presets are serialised via `DungeonGenerationPreset` and persisted as JSON through `DesktopStorageClient`.

---

## Configurable Parameters (UI Sliders)

| Parameter | Range | Default | Description |
|---|---|---|---|
| **Base Budget** | 1 – 100,000 | 500 | Baseline budget that even depth 0 receives. A typical orc costs ~80–170 points (health + damage + speed + stats), so 500 allows 3–6 orcs at level 0. |
| **MaxMonstersPerRoom** | 1 – 200 | 20 | Maximum number of monsters that can be allocated to a single room during spawn. The actual count per room is `random(0, MaxMonstersPerRoom)`. |
| **MaxMonstersPerCorridor** | 1 – 50 | 5 | Maximum number of monsters that can be allocated to a single corridor during spawn. The actual count per corridor is `random(0, MaxMonstersPerCorridor)`. |
| **Species MaxPerLevel** | 1 – 2,000 | 2,000 | Global cap on any single species alive per dungeon level. Overrides the per-species `MonsterConfig.MaxPerLevel` if this value is lower. |

---

## Budget System (`MonsterBudget`)

**File:** `CoreGameEngine\Monsters\MonsterBudget.cs`

### Constants

| Constant | Value | Description |
|---|---|---|
| `MaxBudgetCap` | 100,000 | Absolute maximum budget for any level. |
| `BaseBudget` | 500 | Default baseline budget (overridable via UI slider). |
| `BudgetPerLevel` | 100 | Additional budget added per depth level. At depth 10 this adds ~1,000. |

### Budget Formula

```
baseLine = baseBudget + (depthLevel × BudgetPerLevel)
budget   = random(baseLine, baseLine × multiplier)
budget   = min(budget, MaxBudgetCap)
```

- `multiplier` defaults to **2.5** (spec says 2–3, configurable).
- The `baseBudget` parameter now comes from `SessionConfig.MonsterBaseBudget` (configurable via UI).

### Monster Cost Formula

```
cost = Health + BaseDamage + Speed + Strength + Dexterity + Intelligence
cost = max(1, round(cost))
```

### Affordability Check

A monster is affordable if `spent + cost ? budget × 1.1` (allows up to 10% overshoot).

---

## Spawner Phases (`MonsterSpawner`)

**File:** `CoreGameEngine\Monsters\MonsterSpawner.cs`

### Phase 1: Allocation

For each room on the current depth level:
- Roll `random(0, MaxMonstersPerRoom)` ? desired count.

For each corridor on the current depth level:
- Roll `random(0, MaxMonstersPerCorridor)` ? desired count.

### Phase 2: Fill Rooms

For each room allocation, up to the desired count:
1. Pick a random eligible species (`PickSpecies`).
2. Create the monster at a random offset within the room radius.
3. Compute its cost; if `CanAfford(budget, spent, cost)` is false, stop filling this room.
4. Resolve surface hardness and generate/equip a weapon.
5. Add to the spawned list; increment species count and spent budget.

### Phase 3: Fill Corridors

Same process as rooms, but monsters are placed along the corridor's length axis with random cross-axis offset.

---

## Species Selection (`PickSpecies`)

For each candidate `MonsterConfig`:
1. Skip if `depthLevel < config.MinDepthLevel`.
2. Skip if the species count on this level already meets the cap:
- Cap = `max(config.MaxPerLevel, maxPerLevelOverride)` when the global override is > 0 — this means the slider **raises** the per-species ceiling, allowing more of a species to spawn than its default `MaxPerLevel`.
- When the override is 0 (disabled), `config.MaxPerLevel` alone applies.
3. From the eligible list, pick one uniformly at random.

---

## Per-Species Configuration (`MonsterConfig`)

**File:** `CoreGameEngine\Monsters\MonsterConfig.cs`

| Field | Default | Description |
|---|---|---|
| `SpeciesId` | — | Unique species identifier (e.g. `"orc"`). |
| `DisplayName` | — | Display name shown in HUD / floating text. |
| `BaseHealth` | — | Base maximum health for this species. |
| `HealthRegenPerSecond` | 0 | Health regeneration per second. |
| `SpeedTilesPerSecond` | 3.0 | Movement speed in tiles per second. |
| `BaseDamage` | 10.0 | Base melee damage dealt per hit. |
| `AttackCooldown` | 1.0 | Seconds between melee attacks. |
| `AttackRange` | 1.5 | Melee reach in tiles (centre-to-centre). |
| `VisionRange` | 20.0 | How far the monster can see (in tiles). |
| `VisionArcDegrees` | 120.0 | Forward vision arc in degrees (total cone angle). |
| `BodyMaterialId` | `"mat_flesh"` | Material ID for surface hardness on hit. |
| `LootMaterialId` | `"mat_meat"` | Material ID dropped as meat on death. |
| `LootCount` | 1 | Number of meat items dropped on death. |
| `MinDepthLevel` | 0 | Minimum dungeon depth level to spawn. |
| `MaxPerLevel` | 20 | Max of this species alive per level (capped by global MaxPerLevel slider). |
| `SpawnChance` | 0.9 | Base probability (0–1) of spawning. |
| `BaseStatMin` | 1 | Minimum base stat value at depth 0. |
| `BaseStatMax` | 5 | Maximum base stat value at depth 0. |
| `StatScalePerLevel` | 0.5 | Additional stat points per dungeon depth level. |
| `BaseStamina` | 100.0 | Base maximum stamina. |
| `StaminaRegenPerSecond` | 5.0 | Base stamina regeneration per second. |
| `CollisionRadius` | 0.4 | Circle collision radius in tiles. |
| `SpritePrefix` | `"Sprites/Orc"` | Content path prefix for living body-part sprites. |
| `DeadSpritePath` | `"Sprites/DeadOrc"` | Content path for the corpse sprite. |

---

## Per-Monster Instance Creation

When a monster is created (`CreateMonster`):

| Property | How It's Set |
|---|---|
| Position (X, Y) | Room centre + random offset within radius, or along corridor length. |
| DepthLevel | Inherited from the room/corridor's level index. |
| FacingAngle | `random(0, 2?)` |
| Health | `random(50, 150)` |
| BaseDamage | From `MonsterConfig.BaseDamage`. |
| Strength | `random(scaledMin, scaledMax)` where `scaled = base + depthLevel × StatScalePerLevel`. |
| Dexterity | Same scaling formula. |
| Intelligence | Same scaling formula. |
| Speed | From `MonsterConfig.SpeedTilesPerSecond`. |
| CollisionRadius | From `MonsterConfig.CollisionRadius`. |
| Weapon | Generated and equipped by `MonsterWeaponGenerator` (if item storage is available). |

---

## Service Architecture

```
DungeonGameScene
  ?? new MonsterService(species, defs, seed, itemStorage,
         maxMonstersPerRoom, maxMonstersPerCorridor, baseBudget, maxPerLevelOverride)
       ?? new MonsterSpawner(species, defs, seed, itemStorage,
              maxMonstersPerRoom, maxMonstersPerCorridor, baseBudget, maxPerLevelOverride)

MonsterService.SpawnForLevel(rooms, corridors, depthLevel)
  ?? MonsterSpawner.SpawnForLevel(rooms, corridors, depthLevel, existingMonsters)
       ?? MonsterBudget.ComputeLevelBudget(depthLevel, rng, baseBudget)
       ?? Phase 1: Allocate desired counts per room/corridor
       ?? Phase 2: Fill rooms within budget
       ?? Phase 3: Fill corridors within budget
```

---

## Simulation Tiers

After spawning, `MonsterService.Update()` assigns each monster a simulation tier based on distance to the player:

| Tier | Range | Behaviour |
|---|---|---|
| **Full** | ? 50 tiles | Full AI, animation, pathfinding. |
| **Reduced** | ? 80 tiles | Simplified AI with less frequent updates. |
| **Dormant** | > 80 tiles or different depth | Minimal bookkeeping only. |

Monsters that have ever been activated (`EverActivated = true`) remain at **Full** tier regardless of distance.
