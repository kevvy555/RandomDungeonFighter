# Monster Phase 1 — Gap Analysis Fix Progress

> **Reference spec**: `CoreGameEngine\Documentation\monster_phase1_consolidated_spec_report.md`  
> **Branch**: `ImplementCrafting`  
> **Last updated**: Collision system + spec 2.11.3, 2.15.5, 2.17.4 implemented

---

## Summary

The gap analysis compared the Phase 1 monster spec against the actual implementation and identified three categories of issues:
1. **Category 1** — Correct implementation (no action needed)
2. **Category 2** — Implemented but with wrong values/behaviour
3. **Category 3** — Not implemented / missed entirely

All Category 2 items and the majority of Category 3 items have been implemented. A handful of lower-priority items remain.

---

## ✅ Completed — Category 2 (Config Value / Behaviour Fixes)

| Spec Section | Issue | Fix Applied | File(s) Changed |
|---|---|---|---|
| 2.11.2 | VisionRange was 30, spec says 20 | Changed default to `20f` | `MonsterConfig.cs` |
| 2.11.2 | VisionArcDegrees was 360°, spec says 120° | Changed default to `120f` | `MonsterConfig.cs` |
| 2.10.1 | ReducedTierRange was 50, spec says 30 | Changed to `30f` | `MonsterService.cs` |
| 2.16 / 2.12 | Only 4s investigate timeout, no chase/search phases | Implemented separate `ChaseTimeout = 10s` and `SearchDuration = 20s` with full state transitions | `MonsterAI.cs` |
| 2.3.3 | Fixed BaseHealth = 80 for orcs | Random health 50–150 at spawn time | `MonsterSpawner.cs` |
| 2.18 | Corpse MaxAge = 120s (cleanup removed them) | `MaxAge = float.MaxValue`; cleanup only removes when destroyed by player | `MonsterService.cs`, `WorldEntity.cs` |
| 2.19.3 | AI updated every frame (60Hz+) | 10Hz throttle via `_aiAccumulator` + `AiUpdateInterval = 0.1f`; tier updates still per-frame | `MonsterService.cs` |

---

## ✅ Completed — Category 3 (New Implementations)

### Budget & Spawning System (Spec 2.6, 2.7, 2.8)

| Item | Detail | File(s) |
|---|---|---|
| **Budget curve** (2.6) | `MonsterBudget.ComputeLevelBudget()` — min = level+1, max = level × multiplier (default 2.5), cap 1000, configurable | `MonsterBudget.cs` (new) |
| **Monster cost** (2.7) | `MonsterBudget.ComputeCost()` — health + damage + speed + sum(stats); `CanAfford()` allows 10% overshoot | `MonsterBudget.cs` (new) |
| **Room density** (2.8.2) | Random 0–10 per room, allocated first then budget-gated | `MonsterSpawner.cs` (rewritten) |
| **Corridor spawning** (2.8.2) | Random 0–3 per corridor between junctions, budget-gated; monsters placed along corridor length | `MonsterSpawner.cs` (rewritten) |

### Stat Scaling (Spec 2.5.1)

| Item | Detail | File(s) |
|---|---|---|
| **Base stats 1–5** | `MonsterConfig.BaseStatMin = 1`, `BaseStatMax = 5` | `MonsterConfig.cs` |
| **Depth scaling** | `StatScalePerLevel = 0.5f` (configurable); scaled min/max computed per monster at spawn | `MonsterConfig.cs`, `MonsterSpawner.cs` |
| **Randomised stats** | Strength, Dexterity, Intelligence each rolled independently within scaled range | `MonsterSpawner.cs` |

### Origin Room & Level Containment (Spec 2.9)

| Item | Detail | File(s) |
|---|---|---|
| **Origin room tracking** | `MonsterInstance.OriginRoomCenterX/Y`, `OriginRoomRadius`, `IsCorridorSpawn` — set from `RoomInfo` at spawn | `MonsterInstance.cs`, `MonsterSpawner.cs` |
| **Stairs impassable** | `AStarPathfinder.FindPath(..., excludeStairsAndShafts: true)` — all monster pathfinding calls pass `true`; checks `geometry.IsStairs()` and `geometry.IsShaft()` | `AStarPathfinder.cs`, `MonsterAI.cs` |

### Simulation Tier (Spec 2.10)

| Item | Detail | File(s) |
|---|---|---|
| **Activated-stays-Full** (2.10.2) | `MonsterInstance.EverActivated` flag; once set to `true` during Chase transition, monster stays `SimulationTier.Full` until death or level exit | `MonsterInstance.cs`, `MonsterService.cs`, `MonsterAI.cs` |
| **Correct tier thresholds** | Full = 20 tiles, Reduced = 30 tiles, Dormant beyond | `MonsterService.cs` |

### AI State Machine (Spec 2.14.2)

| Item | Detail | File(s) |
|---|---|---|
| **Full state machine** | `AiBehavior` enum: `Idle`, `Wander`, `Investigate`, `Chase`, `Attack`, `Search`, `Return`, `Dead` | `MonsterInstance.cs` |
| **All transitions implemented** | Idle↔Wander, any→Chase (on sight), Chase→Attack (in range), Chase→Search (10s timeout), Attack→Chase (out of range), Search→Return (20s timeout), Return→Idle (at origin), any stamina-low→Search | `MonsterAI.cs` |
| **Room-bound wandering** (2.14.1) | `TryRoomBoundWander()` — picks random tile within `OriginRoomRadius` of origin center | `MonsterAI.cs` |
| **Corridor wander + turn-back** (2.14.1) | Corridor branch in `TryRoomBoundWander()` — picks random adjacent dug tile (non-stair) | `MonsterAI.cs` |
| **Investigate state** | Future-facing — behaves like Search for now, transitions to Chase on sight or Return on timeout | `MonsterAI.cs` |

### Combat Behaviour (Spec 2.15)

| Item | Detail | File(s) |
|---|---|---|
| **Ally blocking** (2.15.3) | `IsAllyBlocking()` — projects a ray from attacker to player; if any alive ally on same depth is within 0.8 tiles of the line and between attacker/player, attack is blocked | `MonsterAI.cs` |
| **Stamina combat** (2.15.4) | `MovementStaminaDrain = 6/s`, `AttackStaminaCost = 10`, `StaminaLowThreshold = 15`, `StaminaRecoveryThreshold = 50`; monsters back off to Search when low, re-engage only when recovered | `MonsterAI.cs` |
| **Stamina regen** | Regenerates when not in Attack state using `StaminaRegenPerSecond` | `MonsterAI.cs` |

### Leashing (Spec 2.16)

| Item | Detail | File(s) |
|---|---|---|
| **Chase timeout** | 10 seconds without seeing player → transitions to Search | `MonsterAI.cs` |
| **Search duration** | 20 seconds searching near `LastKnownTargetPos` with random nearby tiles | `MonsterAI.cs` |
| **Return behaviour** | Room monsters return to origin room center; corridor monsters return to Wander | `MonsterAI.cs` |

### Vision & LOS (Spec 2.11)

| Item | Detail | File(s) |
|---|---|---|
| **Cone vision** | `CanSee()` — distance check + forward-arc cone check using `VisionArcDegrees` | `MonsterAI.cs` |
| **Bresenham LOS** | `IsLosBlocked()` — walks a Bresenham line checking `geometry.IsDug()` for wall occlusion | `MonsterAI.cs` |
| **Corpse stack LOS blocking** (2.11.3) | `IsLosBlocked()` accepts optional `isExtraBlocked` callback; `MonsterService` passes corpse stack ≥ 2 check | `MonsterAI.cs`, `MonsterService.cs` |

### Corpses & Death (Spec 2.17, 2.18)

| Item | Detail | File(s) |
|---|---|---|
| **CorpseEntity** | `WorldObjectBase` + `IDamageable`; has `CorpseHealth`, `HitCount`, `StackHeight`, `LootMaterialId` | `WorldEntity.cs` (new) |
| **DroppedItemEntity** | `WorldObjectBase` with `ItemId` reference for weapon pickup | `WorldEntity.cs` (new) |
| **Corpse stacking** (2.17.1-3) | `_corpseStackGrid` tracks per-tile stack height; max 3, 4th slides to adjacent tile | `MonsterService.cs` |
| **Weapon drop on death** (2.18) | Reads `Equipment.MainHand`, creates `DroppedItemEntity` at corpse location | `MonsterService.cs` |
| **Corpse persistence** (2.18) | `MaxAge = float.MaxValue`; only removed when destroyed (player attacks it to 0 HP) | `MonsterService.cs`, `WorldEntity.cs` |
| **Corpse is attackable** (2.17.4) | `IDamageable.ApplyDamage()` on `CorpseEntity`; increments `HitCount` for blood marks | `WorldEntity.cs` |
| **Blood mark rendering** (2.17.4) | `MonsterRenderer.DrawBloodSplatters()` — procedural red pixel splatters seeded by position, scales with `HitCount` (up to 30 splatters) | `MonsterRenderer.cs` |
| **Corpse stack visual scaling** | Top corpse in 2+ stack drawn 15% larger per stack level | `MonsterRenderer.cs` |

### Entity Collision System (Spec 2.15.5 + custom)

| Item | Detail | File(s) |
|---|---|---|
| **CollisionService** | Circle-vs-circle collision resolver for all entity pairs | `CollisionService.cs` (new) |
| **Player↔Monster** | Strength-based push — stronger entity pushes through, weaker gets pushed back | `CollisionService.cs`, `SegmentWorld.cs` |
| **Monster↔Monster** | Equal separation push when overlapping | `CollisionService.cs`, `MonsterService.cs` |
| **Monster↔Corpse** | Monsters pushed away from corpses (corpses immovable) | `CollisionService.cs`, `MonsterService.cs` |
| **Player↔Corpse (single)** | Speed bump — player moves at 40% speed, visual scale 1.15× | `CollisionService.cs`, `SegmentWorld.cs`, `GameSessionController.cs` |
| **Player↔Corpse (2+ stack)** | Fully blocks player movement | `CollisionService.cs`, `SegmentWorld.cs` |
| **Corpse pathfinding blocking** (2.15.5) | `AStarPathfinder.FindPath()` accepts `isExtraBlocked` callback; `MonsterService` wires corpse stack ≥ 2 check into all AI pathfinding calls | `AStarPathfinder.cs`, `MonsterAI.cs`, `MonsterService.cs` |
| **MonsterConfig.CollisionRadius** | Configurable per-species collision radius (default 0.4f) | `MonsterConfig.cs`, `MonsterInstance.cs` |

### Weapon Generation (Spec 2.5.3)

| Item | Detail | File(s) |
|---|---|---|
| **MonsterWeaponGenerator** | Creates `ItemInstance` with structural root + finishing part, random material (iron/copper/bronze), random MQ 50-100, connects via Major anchor | `MonsterWeaponGenerator.cs` (new) |
| **Weapon stored & equipped** | Stored in `ItemStorageService`, equipped to `Equipment.MainHand` | `MonsterWeaponGenerator.cs` |

### Save/Load Support (Spec 2.20)

| Item | Detail | File(s) |
|---|---|---|
| **LoadMonsters/LoadCorpses/LoadDroppedItems** | Methods on `MonsterService` to restore from saved state | `MonsterService.cs` |
| **GetMonstersForSave/GetCorpsesForSave/GetDroppedItemsForSave** | Serialization accessors | `MonsterService.cs` |
| **GetConfigBySpecies** | Re-attaches `MonsterConfig` references after deserialization | `MonsterService.cs` |

---

## ⚠️ Remaining — Partially Done

These items have supporting infrastructure but need additional wiring or completion:

### 1. Augment Weapon Tier (Spec 2.5.3) — LOW
**Status**: `MonsterWeaponGenerator` creates structural + finishing only. The "maximum" tier (structural + finishing + augment) is not generated.  
**What's needed**: Add a chance roll (e.g. 20%) to also attach an augment part (from `aug_gem_small`, `aug_spike`, etc.) to the finishing part's augment anchor slot.  
**File**: `MonsterWeaponGenerator.cs`

### 2. Player Direction Tracking for Search (Spec 2.12) — LOW
**Status**: When monsters enter Search, they go to `LastKnownTargetPos` and search randomly nearby. Spec says they should search "in the direction they last saw the player travelling."  
**What's needed**: Track `LastKnownTargetVelocity` (or direction vector) on `MonsterInstance`. Update it each tick the monster can see the player (delta of player positions). In Search state, bias the random search tile selection in that direction.  
**Files**: `MonsterInstance.cs` (add field), `MonsterAI.cs` (update in Chase, use in Search)

---

## ❌ Not Started — Low Priority / Future

These are acknowledged gaps that are intentionally deferred:

| Spec Section | Item | Reason Deferred |
|---|---|---|
| 2.8.3 | Level exit freeze/resume | Dormant tier handles this functionally; explicit freeze flag is cosmetic |
| 2.11.1 | 8 discrete facing directions | Current continuous angle is functionally richer; snapping to 8 dirs would reduce fidelity |
| 2.11.4 | Detection hooks architecture | Partially implicit in code; formal `DetectionConfig` object is future cleanup |
| 2.20.4 | Random seed per unexplored level | Seed is used in spawner but not stored per-level; needed when level generation is lazy |
| 2.15.5 | Corpse jump-over mechanic | Requires animation system; corpse is now a speed bump (single) or block (2+) |
| 2.23 | Game Over animated presentation | Spec wants scaling text animation; current implementation is static; cosmetic only |

---

## Files Created or Significantly Modified

### New Files
| File | Purpose |
|---|---|
| `CoreGameEngine\Monsters\MonsterBudget.cs` | Budget curve computation + monster cost + affordability check |
| `CoreGameEngine\Monsters\MonsterWeaponGenerator.cs` | Random weapon generation for monsters (structural + finishing) |
| `CoreGameEngine\Monsters\WorldEntity.cs` | `CorpseEntity` and `DroppedItemEntity` world objects |
| `CoreGameEngine\Spatial\CollisionService.cs` | Circle-vs-circle entity collision resolver (player↔monster, monster↔monster, player↔corpse, monster↔corpse) |

### Substantially Rewritten
| File | What Changed |
|---|---|
| `CoreGameEngine\Monsters\MonsterAI.cs` | Complete rewrite — full 8-state machine, vision cone, Bresenham LOS, ally blocking, stamina combat, room-bound wandering, corridor wandering, leashing timers, search behaviour |
| `CoreGameEngine\Monsters\MonsterSpawner.cs` | Rewritten to use budget system, corridor spawning, room allocations (0–10), depth-scaled stats, random health 50–150 |
| `CoreGameEngine\Monsters\MonsterService.cs` | Added 10Hz throttle, activated-stays-Full rule, death→corpse transition with stacking, weapon drops, corpse stack grid, save/load methods |
| `CoreGameEngine\Monsters\MonsterInstance.cs` | Added `AiBehavior` enum (8 states), `EverActivated`, `StateTimer`, `OriginRoomCenterX/Y`, `OriginRoomRadius`, `IsCorridorSpawn`, `LastKnownTargetPos` |
| `CoreGameEngine\Monsters\MonsterConfig.cs` | Fixed vision defaults (20 tiles, 120°), added `BaseStatMin/Max`, `StatScalePerLevel`, `BaseStamina`, `StaminaRegenPerSecond` |

### Modified
| File | What Changed |
|---|---|
| `CoreGameEngine\Pathfinding\AStarPathfinder.cs` | Added `excludeStairsAndShafts` parameter; added `isExtraBlocked` callback for corpse stack pathfinding blocking |
| `CoreGameEngine\Spatial\SegmentWorld.cs` | Added `EntityCollisionCallback` delegate, `LastCollisionSpeedMultiplier/ScaleMultiplier`; `TryMove()` now resolves entity collisions |
| `CoreGameEngine\Gameplay\GameSessionController.cs` | Applies `World.LastCollisionSpeedMultiplier` to effective movement speed |
| `GraphicsEngine\Rendering\MonsterRenderer.cs` | `DrawCorpse()` adds blood splatters and stack-based size scaling |
| `GraphicsEngine\Scenes\DungeonGameScene.cs` | Wires entity collision callback in `UpdateMonsters()` |

---

## Testing Checklist

When you're ready to test, verify these behaviours:

- [X] Monsters spawn in both rooms (0–10) and corridors (0–3)
- [ ] Deeper dungeon levels have more/stronger monsters (budget scaling)
- [ ] Monsters have randomised health (50–150 range) — not all identical
- [ ] Monster stats increase with depth level
- [ ] Monsters stay in their room when wandering (don't roam the whole dungeon)
- [ ] Corridor monsters wander back and forth in corridors
- [ ] Monsters detect player within 20 tiles in a 120° forward cone (not behind them)
- [ ] Monsters chase for up to 10 seconds after losing sight, then search for 20 seconds
- [ ] After searching, room monsters return to their origin room
- [ ] Monsters don't attack through other monsters (ally blocking)
- [ ] Monsters back off when stamina is low, re-engage when recovered
- [ ] Monsters don't walk through stairs/shafts
- [] Once activated, monsters stay fully simulated (don't go dormant while on same level)
- [Done] Dead monsters leave a corpse that persists forever (no auto-cleanup)
- [ ] Corpse is attackable and destroyable
- [ ] Corpses stack (max 3 per tile, 4th slides to adjacent)
- [Partial] Monster drops its weapon on death
- [Done] AI runs at ~10Hz (not every frame) — verify via performance; movement should still be smooth

---

## How to Resume

When continuing this work after testing, the priority order for remaining items is:

1. **Corpse LOS blocking** (medium impact — affects stealth gameplay)
2. **Corpse pathfinding interference** (medium impact — corpse piles should block movement)
3. **Augment weapon tier** (low — just a chance roll + part attachment)
4. **Player direction tracking for search** (low — search already works, just not directionally biased)
5. **Blood marks rendering** (low — cosmetic, GraphicsEngine work)
