# Monster Chase and Attack Logic Analysis

## 1. Document Purpose

This document traces the complete chase and attack pipeline for monsters as currently implemented.
It is intended as a reference for understanding the system before making combat experience improvements.

---

## 2. Overview: Two-Phase Update Architecture

Monster logic is split into two update loops running at different rates:

| Loop | Method | Rate | Responsibility |
|------|--------|------|---------------|
| Per-frame | `MonsterAI.UpdateMovement()` | Every frame | Smooth motion, timers, attack execution |
| Throttled | `MonsterAI.UpdateDecisions()` | 10 Hz (0.1s) | Vision, AI state machine, pathfinding |

Both are orchestrated by `MonsterService.Update()`, which is called once per frame from `DungeonGameScene.UpdateMonsters()`.

---

## 3. Layer 1: `MonsterService.Update()` — The Orchestrator

Called every frame from the scene. Runs in 6 sequential phases:

| Phase | What It Does |
|-------|-------------|
| **1. Simulation Tiers** | For each alive monster, computes distance to player. Sets tier to `Full` (?50 tiles), `Reduced` (?80 tiles), or `Dormant` (beyond). Once `EverActivated`, a monster stays `Full` permanently. |
| **2. Per-frame movement** | Calls `MonsterAI.UpdateMovement()` for each alive monster. Collects monsters that return `wantsToAttack = true` into an `attackers` list. |
| **2b. Collision resolution** | Runs `CollisionService.ResolveMonsterPlayerOverlap()` (strength-based push), then clamps monsters to walkable tiles. |
| **3. Throttled AI decisions** | Accumulates `deltaTime`. When ?0.1s has passed, runs `MonsterAI.UpdateDecisions()` for all alive monsters. Then resolves monster?monster and monster?corpse collisions. |
| **4. Death ? Corpse** | Converts dead monsters to `CorpseEntity`, drops equipped weapons, removes from active list. |
| **5–6. Cleanup** | Ages corpses, removes destroyed ones, cleans up blood splatters. |

The `attackers` list is returned to `DungeonGameScene` for damage application.

---

## 4. Layer 2: `MonsterAI.UpdateDecisions()` — AI State Machine (10 Hz)

### 4.1 Key Timing Constants

| Constant | Value | Purpose |
|----------|-------|---------|
| `ChaseTimeout` | 10s | Time chasing without seeing player before switching to Search |
| `SearchDuration` | 20s | Time searching before giving up and returning |
| `StaminaLowRatio` | 10% | Triggers CombatRecovery retreat |
| `StaminaRecoveryRatio` | 75% | Required to re-engage from CombatRecovery |
| `RepathInterval` | 0.5s | A* recomputation rate during Chase |
| `WanderInterval` | 3s | Base time between wander decisions |

### 4.2 State Machine Transitions

```
Idle ??(sees player)??????????????????????????????????????????? Chase
  ?
  ???(wander timer expires)??? Wander ??(sees player)??????????? Chase
                                  ?
                                  ???(path done)??? Idle

Chase ??(in attack range + sees player)??? Attack
  ?      ?
  ?      ???(stamina < 10%)??? CombatRecovery
  ?
  ???(10s with no vision)??? Search

Attack ??(player exits attack range)??? Chase
  ?       ?
  ?       ???(stamina < 10%)??? CombatRecovery
  ?
  ???(loses sight of player)??? Chase

CombatRecovery ??(stamina ? 75% + sees player)??? Chase
  ?
  ???(stamina ? 75% + no vision)??? Search

Search ??(sees player + stamina OK)??? Chase
  ?
  ???(20s expired)??? Return (room monster) / Wander (corridor monster)

Return ??(sees player)??? Chase
  ?
  ???(within 2 tiles of origin)??? Idle
```

### 4.3 Vision Check: `CanSee()`

Three conditions must all pass, in order:

1. **Range check**: `distance² ? VisionRange²` (default 20 tiles)
2. **Cone check**: angle between monster facing and target direction must be within `VisionArcDegrees / 2` (default 120° total = 60° half-arc each side)
3. **Line of sight**: Bresenham line from monster to target position — blocked by undug (solid) tiles or corpse stacks ? 2 high

### 4.4 Pathfinding During Chase

- Every 0.5s (`RepathInterval`), runs `AStarPathfinder.FindPath()` from monster position to `LastKnownTargetPos`
- A* is 4-directional, capped at 2000 node expansions
- Excludes stairs, shafts, and corpse stacks ? 2 high
- **Only active in Chase state** — in Attack state, pathfinding is disabled to prevent positional jitter

### 4.5 CombatRecovery Retreat

When stamina drops below 10%, the monster:
1. Enters `CombatRecovery`, clears current path
2. Computes a retreat point **5 tiles away** from the player (opposite direction)
3. Paths to that retreat point
4. Waits at the retreat point until stamina reaches 75%
5. Re-engages via Chase (or Search if player is no longer visible)

### 4.6 Search Behaviour

- Picks random tiles within ±3 of `LastKnownTargetPos` every 1.5s
- Uses a halved wander interval for faster searching
- If player is re-spotted with sufficient stamina, transitions back to Chase
- After 20s, transitions to Return (room monsters) or back to Wander (corridor monsters)

---

## 5. Layer 3: `MonsterAI.UpdateMovement()` — Per-Frame Motion and Attack Execution

Runs every frame. Handles timers, movement, and the actual attack gate.

### 5.1 Timers and Regeneration

| What | Behaviour |
|------|-----------|
| `AttackCooldownRemaining` | Decremented each frame |
| Health regen | Applied when `Health < MaxHealth` at `HealthRegenPerSecond` |
| Stamina regen | Applied when **not** in Attack state at `StaminaRegenPerSecond` |

**Note:** Stamina does not regenerate during the Attack state.

### 5.2 Movement Logic

| Condition | Behaviour |
|-----------|-----------|
| **Attack state** | Stands still, smoothly rotates to face the player at 2× turn speed |
| **Has a path** | Follows waypoints at `SpeedTilesPerSecond`. Advances to next waypoint when within 0.15 tiles. Reduced tier monsters move at 50% speed. |
| **Chase with no path (fallback)** | Steers directly toward `LastKnownTargetPos` or current player position. Prevents freezing between repath intervals. |

Moving costs **6 stamina per second** (`MovementStaminaDrain`).

### 5.3 Attack Execution Gate

When in `Attack` state on the same depth level as the player, all of the following must be true before an attack fires:

| Check | Condition |
|-------|-----------|
| Range | `distance² ? AttackRange²` (default 1.5 tiles) |
| Swing timer | `SwingTimer ? 0` (weapon swing animation has finished; ~0.25s, scene-driven tick) |
| Attack cooldown | `AttackCooldownRemaining ? 0` (species `AttackCooldownDuration`, e.g. ~1.0s?1.2s) |
| Stamina | `StaminaCurrent ? 10` (cost per swing) |
| Ally blocking | No ally monster within 0.8 tiles of the line from attacker to player |

**Cadence:** `SwingTimer` is **animation-only** (short visual swing). `AttackCooldownRemaining` is the real **rate limit** between player-targeted melee attempts: it is decremented every frame at the start of `UpdateMovement`, and when a player attack fires it is set to `AttackCooldownDuration` (same clock as locked-door attacks, which also set this field).

If all checks pass:
- Faces the player
- Drains 10 stamina
- Sets `AttackCooldownRemaining = AttackCooldownDuration`
- Sets `SwingDuration = 0.25s` and `SwingTimer = 0.25s` (rendered in `MonsterRenderer`)
- Returns `wantsToAttack = true`

### 5.4 Ally Blocking Check: `IsAllyBlocking()`

Projects a line from the attacker to the player. For each other alive monster on the same depth level:
1. Computes the projection of that monster onto the attacker-to-player line
2. Discards if the projection falls outside the attacker-to-player segment (±0.3 tile margin)
3. Computes perpendicular distance from that monster to the line
4. Returns `true` (blocked) if perpendicular distance < 0.8 tiles

---

## 6. Layer 4: Scene-Side Damage Application — `DungeonGameScene.UpdateMonsters()`

When the `attackers` list is returned from `MonsterService.Update()`, for each attacking monster:

| Step | What Happens |
|------|-------------|
| **Damage computation** | `ComputeMonsterAttackDamage()` — uses equipped weapon + `CombatDamageService.ComputeSwingDamage()`. Falls back to `BaseDamage` if no weapon or services available. Damage = `DamagePotential × (Strength / 10.0)` |
| **Apply damage** | `character.ApplyDamage(damage)` — reduces player health directly |
| **Knockback** | Pushes player 0.3 tiles away from attacker (only if destination is walkable) |
| **Blood splatter** | Spawned at player's absolute position |
| **Floating text** | `-{damage}` shown centred on screen, 1.2s lifetime |
| **Death check** | If `Health ? 0`, marks character as dead, saves, transitions to `GameOverScene` |

**Important:** Monster attacks do **not** use the `CombatSwingOrchestrator` pipeline. They bypass weapon stress, durability wear, weapon effects, and instability. The orchestrator is only used for player attacks.

---

## 7. Layer 5: Player Attacking a Monster — `TryPlayerAttackMonster()`

| Step | What Happens |
|------|-------------|
| **Swing pipeline** | `ExecuteOrchestratedSwing()` runs the full 10-step pipeline: stamina drain, weapon stress, durability wear, weapon effects, instability, cascade, magic tick |
| **Target selection** | `MonsterService.TryAttackNearest()` — closest alive monster within 2.0 tiles |
| **Damage application** | `MonsterInstance.ApplyDamage()` — reduces health, sets `Dead` state if ? 0 |
| **Knockback** | Pushes monster 0.3 tiles away from player |
| **Blood splatter** | Spawned at monster's position |
| **Floating text** | `Hit! -{damage}` shown above monster, alternates left/right |

---

## 8. Layer 6: Collision System — `CollisionService`

| Pair | Resolution |
|------|-----------|
| **Player ? Monster** | Strength-based push. Each entity is pushed in proportion to the other's strength share. Circle-vs-circle overlap resolved each frame. |
| **Monster ? Monster** | Mutual push-apart. Resolved at 10 Hz after AI decisions. |
| **Monster ? Corpse** | Push-apart with corpse stack awareness. Resolved at 10 Hz. |
| **Player ? Corpse (single)** | Speed bump: 40% speed reduction + 1.15× visual scale. |
| **Player ? Corpse (stack ? 2)** | Fully blocks movement — player position reverted to previous position. |

---

## 9. Data: Orc Configuration (`MonsterConfig`)

| Property | Value |
|----------|-------|
| `BaseHealth` | 80 HP |
| `HealthRegenPerSecond` | 0.5 HP/s |
| `SpeedTilesPerSecond` | 2.5 tiles/s |
| `BaseDamage` | 12 |
| `AttackCooldown` | 1.2s (currently unused as a gate) |
| `AttackRange` | 1.5 tiles |
| `VisionRange` | 20 tiles |
| `VisionArcDegrees` | 120° (MonsterConfig default) |
| `BaseStamina` | 100 |
| `StaminaRegenPerSecond` | 5/s |
| `BaseStatMin` | 1 |
| `BaseStatMax` | 5 |
| `StatScalePerLevel` | 0.5 per depth level |

---

## 10. Known Gaps and Issues

| Area | Current Behaviour | Issue |
|------|------------------|-------|
| **Attack cooldown** | `MonsterConfig.AttackCooldown` (1.2s) is stored and decremented but **never checked** before allowing an attack | Monsters attack every 0.25s (4×/s) instead of the intended ~0.8×/s |
| **Monster damage pipeline** | Monster attacks bypass `CombatSwingOrchestrator` entirely | No weapon stress, no durability, no effects — asymmetric with player attacks |
| **Stamina regen in Attack** | Stamina does not regenerate in Attack state | With 10 stamina per swing and no regen, monsters hit CombatRecovery after ~10 attacks, then retreat for a long time |
| **Knockback distance** | Fixed 0.3 tiles in both directions | Very small; may be imperceptible at normal game speed |
| **Ally blocking radius** | 0.8-tile perpendicular threshold | May block most monsters from ever attacking when grouped around the player |
| **Simulation tier distances** | Full: ?50 tiles, Reduced: ?80 tiles | Significantly larger than spec (spec: Full ?20, Reduced ?30) |

---

## 11. File Locations

| File | Purpose |
|------|---------|
| `CoreGameEngine/Monsters/MonsterAI.cs` | AI state machine, vision, pathfinding decisions, movement, attack execution |
| `CoreGameEngine/Monsters/MonsterInstance.cs` | Per-monster data model (state, position, timers, path, equipment) |
| `CoreGameEngine/Monsters/MonsterService.cs` | Top-level orchestrator: update loop, death transitions, corpse management, attack/corpse hit methods |
| `CoreGameEngine/Monsters/MonsterConfig.cs` | Species configuration record + `SimulationTier` enum |
| `CoreGameEngine/Pathfinding/AStarPathfinder.cs` | Grid A* pathfinder, 4-directional, 2000 node cap |
| `CoreGameEngine/Services/CombatDamageService.cs` | Computes swing damage, ore resistance, and swing interval from weapon stats |
| `CoreGameEngine/Services/CombatSwingOrchestrator.cs` | Full 10-step player swing pipeline (stamina, stress, durability, effects, instability, cascade) |
| `CoreGameEngine/Services/CombatTuning.cs` | Centralised numeric tuning constants for the combat economy |
| `CoreGameEngine/Spatial/CollisionService.cs` | Circle-vs-circle collision resolution for all entity pairs |
| `GraphicsEngine/Scenes/DungeonGameScene.cs` | Scene-side: spawning, ticking AI, applying attack damage to player, player attack dispatch |
