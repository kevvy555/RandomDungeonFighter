# Random Dungeon Fighter — Full Combat Pipeline Analysis

> **Coverage**: Player → Monster attacks and Monster → Player attacks.  
> **Version**: Current codebase on branch `ImplementCrafting`.  
> **Projects touched**: `GraphicsEngine`, `CoreGameEngine`.

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Class and Service Inventory](#2-class-and-service-inventory)
3. [Player → Monster Attack: Stage-by-Stage](#3-player--monster-attack-stage-by-stage)
4. [Monster → Player Attack: Stage-by-Stage](#4-monster--player-attack-stage-by-stage)
5. [The 9-Step Damage Pipeline (Shared)](#5-the-9-step-damage-pipeline-shared)
6. [Severance Cascade](#6-severance-cascade)
7. [Post-Combat Visual and Audio Effects](#7-post-combat-visual-and-audio-effects)
8. [Architecture Diagram (Mermaid)](#8-architecture-diagram-mermaid)
9. [Data Flow Diagram — Player → Monster (Mermaid)](#9-data-flow-diagram--player--monster-mermaid)
10. [Data Flow Diagram — Monster → Player (Mermaid)](#10-data-flow-diagram--monster--player-mermaid)

---

## 1. Architecture Overview

The combat system is split across two layers:

| Layer | Project | Responsibility |
|---|---|---|
| **GraphicsEngine** | `GraphicsEngine` | Input detection, frame loop, camera, rendering, floating text, sound, VFX |
| **Domain (Core)** | `CoreGameEngine` | All combat logic — damage, wounds, organs, bleed, severance, AI, hit/miss |

The two layers communicate through:
- **DungeonGameScene** (GraphicsEngine) calling **MonsterService** and **CombatService** (Core) directly.
- **MonsterService** returning result value types (`AttackMonsterResult`, `List<MonsterInstance>`) to the scene.
- **CombatService** returning `SeveranceReport?` to the caller.

**Core design invariant**: `CoreGameEngine` has zero dependency on MonoGame or Nez. All rendering is the exclusive concern of `GraphicsEngine`.

---

## 2. Class and Service Inventory

### GraphicsEngine (rendering/orchestration layer)

| Class | File | Role |
|---|---|---|
| `DungeonGameScene` | `Scenes/DungeonGameScene.cs` | Master game scene. 3326-line frame loop owner. Wires all services in constructor. Owns both combat entry points. |
| `DungeonRenderer` | (inner class, same file) | Nez `Renderer` subclass. Calls `DungeonGameScene.RenderDungeon()` from the Nez render pipeline. |
| `MonsterRenderer` | `Rendering/MonsterRenderer.cs` | Per-species sprite rendering, walk cycle animation, health bars, equipped weapon textures. |
| `FloatingTextManager` | `Rendering/FloatingTextManager.cs` | Spawns, ticks (drift + fade), and draws yellow floating damage numbers over world-space positions. |
| `SeveredLimbManager` | `Rendering/SeveredLimbManager.cs` | Manages severed limb projectile animations when a body part is chopped off. |
| `SwingAnimState` | `Rendering/SwingAnimState.cs` | Tracks the player weapon swing visual arc animation (activated on every click). |
| `MiningSwingHandler` | `Scenes/MiningSwingHandler.cs` | Wraps left-click dig/attack input for underground mode. Calls `ProcessDigSwing`. |
| `ItemPickupHandler` | `Scenes/ItemPickupHandler.cs` | Handles right-click loot from corpses, dropped weapons, and limbs. |
| `SoundService` | `Services/SoundService.cs` | Plays positional and non-positional sounds. Combat sounds: `PlayerSwing`, `WeaponHit`, `WeaponMiss`, `MonsterSwing`, `MonsterDamage`, `PlayerDamage`. |
| `CharacterBodyRenderer` | `Rendering/CharacterBodyRenderer.cs` | Draws layered body part sprites for both player and monsters with walk cycle blending. |
| `DungeonTileRenderer` | `Rendering/DungeonTileRenderer.cs` | Draws floor, wall, stairs, blood splatters, monster sprites, player sprite, dropped limbs. |

### CoreGameEngine — Combat Pipeline

| Class | File | Role |
|---|---|---|
| `CombatService` | `Combat/CombatService.cs` | **Thin orchestrator**. Single public entry point for all combat. Routes: pipeline → outcome processor → pool return. |
| `DamagePipelineService` | `Combat/Pipeline/DamagePipelineService.cs` | Owns the fixed 9-step `IPipelineStep[]`. Runs pure calculation. Returns pooled `DamageReport`. |
| `CombatOutcomeProcessor` | `Combat/CombatOutcomeProcessor.cs` | Consumes `DamageReport`. Applies ALL side effects: armour durability, `IsDead`, `DeathState`, severance. |
| `DamageReport` | `Combat/Pipeline/DamageReport.cs` | **Pooled value object**. Captures all 9-step outcomes. Zero side effects. |
| `DamageReportPool` | `Combat/Pipeline/DamageReportPool.cs` | Object pool for `DamageReport` — prevents per-hit GC allocation. |
| `PipelineContext` | `Combat/Pipeline/PipelineContext.cs` | Context passed through each step: `Target`, `Damage`, `Config`, `Rng`. |
| `PipelineStepConfig` | `Combat/Pipeline/PipelineStepConfig.cs` | Controls per-step overrides: `SkipHitLocation`, `SkipArmourResolution`, `TargetPart` (aimed strikes). |
| `AttackDefinition` | `Combat/AttackDefinition.cs` | Input descriptor: `RawDamage`, `StrikeIntensity`, `WeaponSurfaceHardness`, `WeaponType`. |
| `DamagePacket` | `Combat/DamagePacket.cs` | Internal pipeline carrier. Created from `AttackDefinition.ToDamagePacket(attackerId)`. |
| `CombatTarget` | `Combat/CombatTarget.cs` | Wraps: `CreatureEntity Target`, `AttackDefinition Attack`, `BodyPartType? ForcedHitLocation`. |
| `CombatSource` | `Combat/CombatSource.cs` | Attacker attribution: `AttackerId`, `AttackerName`. Created via `CombatSource.FromCreature(id, name)`. |
| `SeveranceReport` | `Combat/SeveranceReport.cs` | Output of `SeveranceService`: severed part, destroyed organs, scrap entries, bleed rate applied, `PlacedObject` created. |
| `SeveranceService` | `Combat/SeveranceService.cs` | 4-step severance cascade: detach worn items → destroy child organs → apply bleed spike → create `PlacedObject`. |

### CoreGameEngine — Pipeline Steps

| Step # | Class | File | Calculates |
|---|---|---|---|
| 1 | `HitLocationStep` | `Combat/Pipeline/Steps/HitLocationStep.cs` | Which body part was hit, using weighted random selection from the target's `BodyParts`. |
| 2 | `ArmourResolutionStep` | `Combat/Pipeline/Steps/ArmourResolutionStep.cs` | Armour protection at the hit body part. Reduces `DamageAfterArmour`. Records `ArmourBreakEntries`. |
| 3 | `WoundStep` | `Combat/Pipeline/Steps/WoundStep.cs` | `WoundSeverity`: `None / Scratch / Cut / DeepWound / Severed` based on damage thresholds. |
| 4 | `TissueDepthStep` | `Combat/Pipeline/Steps/TissueDepthStep.cs` | `PenetrationDepth`: how deep into tissue layers the wound reaches. |
| 5 | `WoundDepthStep` | `Combat/Pipeline/Steps/WoundDepthStep.cs` | Whether depth is sufficient to reach organs. |
| 6 | `OrganDamageStep` | `Combat/Pipeline/Steps/OrganDamageStep.cs` | Applies damage to struck organs: `Scratch`=0.1, `Cut`=0.3, `DeepWound`=0.7, `Severed`=1.0 multiplier. |
| 7 | `InjuryEffectStep` | `Combat/Pipeline/Steps/InjuryEffectStep.cs` | Triggers injury effects (stagger, slow, etc.) defined per species in `InjuryEffectDefinitionService`. |
| 8 | `CriticalInjuryStep` | `Combat/Pipeline/Steps/CriticalInjuryStep.cs` | Checks death conditions via `CriticalInjuryService`. Sets `IsLethal`. Starts `DeathTimerService` countdowns for vital organ hits. |
| 9 | `BleedStep` | `Combat/Pipeline/Steps/BleedStep.cs` | Calculates `BleedRateChange` from the hit part's `ActiveBleedRate`. |

### CoreGameEngine — Supporting Services

| Class | File | Role |
|---|---|---|
| `HitLocationService` | `Physical/Body/HitLocationService.cs` | Weighted random body part selection. |
| `WoundService` | `Physical/Body/WoundService.cs` | Maps damage amount to `WoundSeverity` enum. |
| `ArmourResolutionService` | `Combat/Pipeline/ArmourResolutionService.cs` | Pure armour calculation. |
| `TissueDepthService` | `Combat/Pipeline/TissueDepthService.cs` | Tissue layer penetration depth calculation. |
| `WoundDepthService` | `Combat/Pipeline/WoundDepthService.cs` | Organ reachability rolling. |
| `InjuryEffectService` | `Combat/Injuries/InjuryEffectService.cs` | `ComputeActiveEffects` — evaluates species injury effect triggers. |
| `InjuryEffectDefinitionService` | `Combat/Injuries/InjuryEffectDefinitionService.cs` | Loads JSON injury effect definitions per species from `Data/InjuryEffects/`. |
| `CriticalInjuryService` | `Combat/CriticalInjuryService.cs` | `CheckDeathConditions` — evaluates instant death vs death timer. |
| `DeathTimerService` | `Combat/DeathTimerService.cs` | Ticks vital organ failure countdowns per game-second. |
| `BleedService` | `Physical/Body/BleedService.cs` | Per-tick bleed drain from all wounded body parts. Returns `DeathOccurred` if blood depleted. |
| `EquipService` | `Physical/Equipment/EquipService.cs` | `ForceUnequip` — used by `SeveranceService` to detach worn items on severed parts. |
| `SpeciesDefinitionService` | `Physical/Species/SpeciesDefinitionService.cs` | `GetDefinition(speciesId)` — provides `SpeciesDefinition` including `SeveranceBleedRates`. |
| `SpeciesDefinitionStore` | `Physical/Species/SpeciesDefinitionStore.cs` | In-memory registry of all species definitions. Seeded by `InitialSpeciesData.SeedAll()`. |

### CoreGameEngine — Monster System

| Class | File | Role |
|---|---|---|
| `MonsterService` | `Monsters/MonsterService.cs` | Top-level orchestrator. Manages monster list, AI throttling (10Hz), death→corpse transitions, blood splatters. Exposes `TryPlayerAttackMonster()` and `Update()` (returns attackers list). |
| `MonsterAI` | `Monsters/MonsterAI.cs` | Static AI class implementing the 7-state machine. `UpdateDecisions()` at 10Hz; `UpdateMovement()` every frame. |
| `MonsterInstance` | `Monsters/MonsterInstance.cs` | Per-monster state: position (X, Y), `AiBehavior`, stats, `CurrentPath`, `SwingTimer`, `AttackCooldownRemaining`, `BodyParts`, `Blood`, `DeathState`. |
| `MonsterSpawner` | `Monsters/MonsterSpawner.cs` | Budget-based monster spawning per dungeon level/room/corridor. |
| `CollisionService` | `Spatial/CollisionService.cs` | Resolves all collision categories: monster-player, monster-monster, monster-corpse, player-corpse, player/monster-door-panel. |
| `AStarPathfinder` | `Pathfinding/AStarPathfinder.cs` | A* grid pathfinding with door and corpse blocking callbacks. |

### CoreGameEngine — Entity Base

| Class | File | Role |
|---|---|---|
| `CreatureEntity` | `Physical/CreatureEntity.cs` | Abstract base for player character and monsters. Holds: `IsDead`, `IsActive`, `Health`, `MaxHealth`, `BodyParts`, `Blood`, `DeathState`, `TotalBleedRate`. |

---

## 3. Player → Monster Attack: Stage-by-Stage

### Stage 1 — Input Detection (GraphicsEngine)

**File**: `DungeonGameScene.Update()` (~line 605)  
**Trigger**: `mouse.LeftButton == Pressed && _prevMouse.LeftButton == Released && !IsMouseOverHud()`

```
Input detected → left mouse click, not over HUD
```

**Actions**:
1. Compute `damage = character.BaseDamage * _sessionController.GetPlayerInjuryAttackSpeedMultiplier()`
2. Play `GameSoundId.PlayerSwing` via `SoundService.Play()`
3. Call `_sessionController.TryAttackAt(target.X, target.Y, damage)` (session-level bookkeeping)
4. Activate weapon swing animation: `_swingAnim.Activate()`

**Classes involved**: `DungeonGameScene`, `SoundService`, `GameSessionController`, `SwingAnimState`

---

### Stage 2 — Attack Routing (GraphicsEngine)

**File**: `DungeonGameScene.TryPlayerAttackMonster(double damage)` (~line 3193)

```
TryPlayerAttackMonster(damage)
  └→ if false AND TryPlayerAttackCorpse(damage) = false
       └→ Play GameSoundId.WeaponMiss
```

**Actions**:
1. Resolve player absolute world position from segment offset:  
   `playerAbsX = seg.SegX * segSize + world.Player.X`
2. Look up current dungeon depth level via `digState.DungeonLayout.ResolveLevelIndex(playerAbsZ)`
3. Forward call to `_monsterService.TryPlayerAttackMonster(playerAbsX, playerAbsY, playerAbsZ, depthLevel, damage, playerDexterity, geometry, doors)`
4. If result is `null` → no monster in range → try corpse → if still nothing → play miss sound

**Classes involved**: `DungeonGameScene`, `MonsterService`

---

### Stage 3 — Monster Selection and Hit/Miss Roll (CoreGameEngine)

**File**: `MonsterService.TryPlayerAttackMonster()` (~line 981)  
→ delegates to `MonsterService.TryAttackNearest()` (~line 541)

```
TryPlayerAttackMonster(...)
  └→ TryAttackNearest(playerAbsX, playerAbsY, depthLevel, damage, playerDexterity)
       └→ Find nearest alive monster within meleeRange=2.0 tiles on same depth level
       └→ hitChance = clamp(0.70 + (playerDex - monsterDex) * 0.02, 0.25, 0.95)
       └→ Roll: rng.NextDouble()
            If > hitChance → return (monster, 0.0)  [MISS]
            If ≤ hitChance → continue to pipeline    [HIT]
```

**Hit chance formula**:
- Base: 70%
- Per dexterity advantage point: +2%
- Clamped: 25% minimum, 95% maximum

**After hit/miss roll**, `TryPlayerAttackMonster` also:
- Performs LOS door-block check: `MonsterAI.IsLosBlocked(player → monster, geometry, doors)`
- If door blocks LOS: returns `null` (attack blocked by door)

**Classes involved**: `MonsterService`, `MonsterAI` (LOS check)

---

### Stage 4 — Combat Pipeline Invocation (CoreGameEngine)

**File**: `MonsterService.TryAttackNearest()` (~line 574)

```
AttackDefinition {
  RawDamage = damage,
  StrikeIntensity = damage,
  WeaponSurfaceHardness = 0.0,
  WeaponType = WeaponType.Blunt
}
CombatTarget { Target = monster, Attack = attackDef }
CombatSource.FromCreature(default, "Player")

CombatService.ResolveCombat(target, source, speciesDef)
```

**Classes involved**: `AttackDefinition`, `CombatTarget`, `CombatSource`, `CombatService`

---

### Stage 5 — CombatService Orchestration (CoreGameEngine)

**File**: `CombatService.ResolveCombat()` (line 37)

```
damage = target.Attack.ToDamagePacket(source.AttackerId)
config = PipelineStepConfig.CombatDefault   [or aimed-strike config]
report = _pipeline.ResolveDamage(target.Target, damage, config, _rng)
severanceReport = _outcomeProcessor.ProcessOutcome(target.Target, report, source, speciesDef)
_pipeline.ReturnReport(report)
return severanceReport
```

**Classes involved**: `CombatService`, `DamagePipelineService`, `CombatOutcomeProcessor`, `DamageReportPool`

---

### Stage 6 — 9-Step Damage Pipeline (CoreGameEngine)

**File**: `DamagePipelineService.ResolveDamage()` (line 67)

```
report = pool.Acquire()
context = PipelineContext { Target=monster, Damage=packet, Config=config, Rng=rng }

foreach step in [
  HitLocationStep,       // Step 1
  ArmourResolutionStep,  // Step 2
  WoundStep,             // Step 3
  TissueDepthStep,       // Step 4
  WoundDepthStep,        // Step 5
  OrganDamageStep,       // Step 6
  InjuryEffectStep,      // Step 7
  CriticalInjuryStep,    // Step 8
  BleedStep              // Step 9
]:
    step.Execute(context, report)

return report
```

See Section 5 for full per-step detail.

**Classes involved**: `DamagePipelineService`, `HitLocationStep`, `ArmourResolutionStep`, `WoundStep`, `TissueDepthStep`, `WoundDepthStep`, `OrganDamageStep`, `InjuryEffectStep`, `CriticalInjuryStep`, `BleedStep`, `PipelineContext`, `DamageReport`

---

### Stage 7 — Outcome Processing / Side Effects (CoreGameEngine)

**File**: `CombatOutcomeProcessor.ProcessOutcome()` (line 40)

```
if report.HitBodyPart == null → return null  [no hit registered]

ApplyArmourDurability(target, report)   // records armour break entries

if report.IsLethal:
  monster.IsDead = true
  monster.IsActive = false
  monster.Health = 0f
  monster.DeathState = { IsDead=true, CauseOfDeath="Killed by Player" }

if report.WoundSeverityResult == Severed AND !part.IsSevered:
  severanceReport = SeveranceService.ProcessSeverance(monster, hitPart, speciesDef)

return severanceReport
```

**Classes involved**: `CombatOutcomeProcessor`, `SeveranceService`, `EquipService`, `CreatureEntity`

---

### Stage 8 — Post-Pipeline: State Sync and Severance VFX Bridge (CoreGameEngine)

**File**: `MonsterService.TryAttackNearest()` (line 591+)

```
if monster.IsDead AND monster.State == MonsterState.Alive:
  monster.State = MonsterState.Dead    // triggers death→corpse transition next frame

if severanceReport is not null:
  monster.ClearRecentlySeveredParts()
  limbInfo = severanceReport.ToSeveredLimbInfo(damage)
  monster.InjectSeveredPart(limbInfo)
  PlacedObjectSink?.Add(severanceReport.CreatedPlacedObject)   // stores in world

return AttackMonsterResult(monster, damage/(1 + surfaceHardness), monster.X, monster.Y, severed)
```

Then `TryPlayerAttackMonster` wraps that result:
```
monster.AttackCooldownRemaining = max(current, 0.15f)   // brief stagger on hit monster
monster.X += knockback direction * KnockbackDistance     // 0.3 tile knockback
AddBloodSplatter(monster.X, monster.Y, ...)              // blood at monster position
return AttackMonsterResult(monster, dealt, worldX, worldY, severedParts)
```

**Classes involved**: `MonsterService`, `MonsterInstance`, `SeveranceReport`, `BloodSplatter`

---

### Stage 9 — Graphics Response: Floating Text and VFX (GraphicsEngine)

**File**: `DungeonGameScene.TryPlayerAttackMonster()` (line 3220+)

```
// Convert monster world position → screen position
localX = result.WorldX - seg.SegX * segSize
localY = result.WorldY - seg.SegY * segSize
screenX = localX * tileSize - cameraPx.X
screenY = localY * tileSize - cameraPx.Y - tileSize * 0.5

if result.Dealt <= 0:
  SoundService.PlayAt(WeaponHit, worldX, worldY)
  FloatingTextManager.Spawn("Miss!", screenPos, lifetime=1.0)
  return true

SoundService.PlayAt(WeaponHit, worldX, worldY)
SoundService.PlayAt(MonsterDamage, worldX, worldY)
FloatingTextManager.Spawn("Hit! -N", screenPos, lifetime=1.2)

if result.SeveredParts.Count > 0:
  for each severed limb:
    SeveredLimbManager.Spawn(screenX, screenY, partType, mass, damage, dirX, dirY, worldX, worldY, depthLevel, dungeonIndex, tileSize)
    FloatingTextManager.Spawn("ARM severed!", screenPos - 20px, lifetime=1.5)
```

**Messages output**:
- `"Miss!"` — yellow floating text at monster screen position, 1.0s lifetime
- `"Hit! -N"` — yellow floating text at monster screen position, 1.2s lifetime
- `"[PARTNAME] severed!"` — yellow floating text 20px above hit position, 1.5s lifetime

**Classes involved**: `DungeonGameScene`, `FloatingTextManager`, `SeveredLimbManager`, `SoundService`

---

### Stage 10 — Death → Corpse Transition (CoreGameEngine, next frame)

**File**: `MonsterService.Update()` Phase 4 (~line 346)

```
for each monster where State == MonsterState.Dead:
  (corpseX, corpseY) = FindCorpsePlacement(death tile, up to 3 high, slide to adjacent if full)
  monster.X = corpseX; monster.Y = corpseY
  monster.DeathState = { IsDead=true, FacingAngleAtDeath=..., BloodColorPacked=..., StackHeight=N }
  if monster.MainHandItemId: DroppedItems.Add(DroppedItemEntity { ... })
  if monster.MonsterTier == Boss: check DungeonObjectiveCompleted event
  _deadMonsters.Add(monster); _monsters.Remove(monster)
```

**Corpse stacking rule**: Max 3 per tile. 4th corpse slides to adjacent tile with lowest stack.

**Boss death**: Fires `DungeonObjectiveCompleted` event → `DungeonGameScene.OnDungeonObjectiveCompleted()` → sets `_completionOverlayTimer = 5f`, adds `DungeonCompletionRecord` to character.

---

### Stage 11 — Bleed (ongoing, per-frame)

**File**: `DungeonGameScene.UpdateMonsters()` → `MonsterService.Update()` Phase 3b

```
foreach alive monster:
  bleedResult = BleedService.Update(monster, deltaTime)
  if bleedResult.DeathOccurred: monster.State = Dead
```

Also generates bleeding trail blood splatters every 0.25s for wounded monsters.

---

### Stage 12 — Rendering (GraphicsEngine, every frame)

**File**: `DungeonGameScene.RenderDungeon()` → `DrawBasicTilePath()` or `DrawContourMaskPath()`

```
DungeonRenderer.Render(scene)
  └→ scene.RenderDungeon(spriteBatch)
       └→ DrawBasicTilePath(sb, origin, map)
            └→ DungeonTileRenderer.DrawMonsters(sb, origin)
                 └→ MonsterRenderer.Draw(...)
                      for each alive monster:
                        CharacterBodyRenderer → draw body parts sprites
                        Draw health bar above monster
                        ItemRenderer → draw equipped weapon
                      for each dead monster (corpse):
                        Draw dead sprite with stack offset
                      MonsterRenderer.DrawBloodSplatters(...)
            └→ DungeonTileRenderer.DrawPlayerSprite(sb, origin)
       └→ DrawSeveredLimbs(sb)
            └→ SeveredLimbManager.Draw(sb)
       └→ DrawFloatingTexts(sb)
            └→ FloatingTextManager.Draw(sb)
```

**Render order** (back to front):
1. Floor tiles
2. Wall tiles
3. Blood splatters (at world positions)
4. Dropped limbs (floor items)
5. Monsters (alive: body sprites; dead: corpse sprites with health bars)
6. Player sprite
7. Doors
8. Contour lines (optional)
9. Debug overlays (optional)
10. Severed limb VFX (screen-space projectiles)
11. Floating text numbers (screen-space)

---

## 4. Monster → Player Attack: Stage-by-Stage

### Stage 1 — AI Decision Update (CoreGameEngine, 10Hz throttled)

**File**: `MonsterService.Update()` Phase 3 (~line 271) → `MonsterAI.UpdateDecisions()`

```
_aiAccumulator += deltaTime
if _aiAccumulator >= 0.1f:   [10Hz gate]
  _aiAccumulator = 0
  for each alive monster:
    MonsterAI.UpdateDecisions(monster, playerX, playerY, ...)
      └→ CanSee(monster → player, visionRange, visionArcDegrees, LOS raycast)
      └→ State machine transitions:
           Idle/Wander: canSeePlayer → TransitionToChase
           Chase: in attack range → Behavior = Attack; stop moving
           Attack: out of range → Behavior = Chase
           CombatRecovery: stamina < 10% → retreat; stamina ≥ 75% → re-engage
           Search: 20s without sight → Return
           Return: reaches origin → Idle
```

**Constants**:
- Vision check: on same depth level only
- Chase timeout: 10 seconds without seeing player → Search
- Search duration: 20 seconds → Return
- Combat recovery: enter at 10% stamina, exit at 75% stamina

**Classes involved**: `MonsterService`, `MonsterAI`, `AStarPathfinder`, `VoxelGeometryState`

---

### Stage 2 — Per-Frame Movement and Attack Trigger (CoreGameEngine, every frame)

**File**: `MonsterService.Update()` Phase 2 (~line 238) → `MonsterAI.UpdateMovement()`

```
for each alive monster:
  wantsAttack = MonsterAI.UpdateMovement(monster, playerX, playerY, deltaTime, ...)
    └→ Regenerate stamina (if not in Attack state) and health
    └→ Door interaction: open unlocked doors; attack locked doors
    └→ Path-following locomotion (if CurrentPath not null):
         Lerp facing toward waypoint (TurnSpeedRadiansPerSec = 8 rad/s)
         Advance position toward waypoint at SpeedTilesPerSecond * BloodSpeedMultiplier
    └→ In Attack state: stand still, face player
    └→ Attack trigger check:
         Behavior == Attack
         AND DepthLevel == playerDepthLevel
         AND distSq ≤ AttackRange²
         AND SwingTimer ≤ 0
         AND stamina ≥ 10
         AND NOT IsAllyBlocking(...)
         AND NOT IsDoorBlockingAttack(...)
         → monster.SwingTimer = 0.25f
         → monster.StaminaCurrent -= 10
         → return true  [wantsAttack]

  if wantsAttack:
    hitChance = clamp(0.70 + (monsterDex - playerDex) * 0.02, 0.25, 0.95)
    if rng.NextDouble() ≤ hitChance: attackers.Add(monster)
```

**Attack conditions summary**:
| Condition | Value |
|---|---|
| State machine state | `AiBehavior.Attack` |
| Depth level match | `monster.DepthLevel == playerDepthLevel` |
| Range check | `dist ≤ monster.AttackRange` |
| Swing cooldown | `SwingTimer ≤ 0` (0.25s between swings) |
| Stamina | `StaminaCurrent ≥ 10` |
| Ally blocking | No other monster between attacker and player |
| Door blocking | No closed door between attacker and player |

**Hit chance formula**:
- Base: 70%
- Per dexterity advantage point: +2%
- Clamped: 25% minimum, 95% maximum

**Classes involved**: `MonsterAI`, `CollisionService` (ally/door blocking checks)

---

### Stage 3 — Attack Damage Application (GraphicsEngine + CoreGameEngine)

**File**: `DungeonGameScene.UpdateMonsters()` (~line 3057)

```
attackers = _monsterService.Update(...)

if attackers.Count > 0:
  for each attacker in attackers:
    damage = _monsterService.ComputeAttackDamage(attacker, _combatDamage)

    AttackDefinition {
      RawDamage = damage,
      StrikeIntensity = damage,
      WeaponSurfaceHardness = attacker.SurfaceHardness,
      WeaponType = WeaponType.Blunt
    }
    CombatTarget { Target = character [player CreatureEntity], Attack = attackDef }
    CombatSource.FromCreature(attacker.Id, attacker.Name)

    severanceReport = _combatService.ResolveCombat(combatTarget, combatSource)

    if severanceReport?.CreatedPlacedObject != null:
      _sessionController.CurrentDigState.PlacedObjects.Add(...)
```

`ComputeAttackDamage()` uses the monster's equipped weapon stats (if any) via `MiningDamageService`, otherwise falls back to `monster.BaseDamage`.

**Classes involved**: `DungeonGameScene`, `MonsterService`, `CombatService`, `AttackDefinition`, `CombatTarget`, `CombatSource`

---

### Stage 4 — CombatService Orchestration (CoreGameEngine)

Identical to Player→Monster Stage 5. The **same `CombatService.ResolveCombat()`** is called with the player's `CreatureEntity` as `Target`.

```
damage = attackDef.ToDamagePacket(attacker.Id)
config = PipelineStepConfig.CombatDefault
report = _pipeline.ResolveDamage(playerCharacter, damage, config, _rng)
severanceReport = _outcomeProcessor.ProcessOutcome(playerCharacter, report, source, null)
_pipeline.ReturnReport(report)
return severanceReport
```

---

### Stage 5 — 9-Step Damage Pipeline Against Player (CoreGameEngine)

Identical 9-step pipeline as Player→Monster, but `context.Target = playerCharacter`.

The player `CreatureEntity` is the combat target. All body parts, armour, organs, and bleed state belong to the player's `CreatureEntity`.

---

### Stage 6 — Outcome Processing on Player (CoreGameEngine)

**File**: `CombatOutcomeProcessor.ProcessOutcome()` — same code path, player as target.

```
if IsLethal:
  player.IsDead = true
  player.IsActive = false
  player.Health = 0f
  player.DeathState = { IsDead=true, CauseOfDeath="Killed by [MonsterName]" }

if WoundSeverity == Severed AND !part.IsSevered:
  severanceReport = SeveranceService.ProcessSeverance(player, hitPart, null)
```

If the player character dies (`IsLethal`), control returns to the scene.

---

### Stage 7 — Post-Combat: Sound, Knockback, Blood (GraphicsEngine)

**File**: `DungeonGameScene.UpdateMonsters()` (~line 3093)

```
// Sound
SoundService.PlayAt(MonsterSwing, attacker.X, attacker.Y)
SoundService.Play(WeaponHit)
SoundService.Play(PlayerDamage)

// Knockback: push player away from monster
kbDir = normalize(playerAbsPos - attacker.pos)
newPlayerPos = player.pos + kbDir * 0.3
if world.IsWalkable(newPos): player.X = newPos.X; player.Y = newPos.Y

// Blood splatter at player position
_monsterService.AddBloodSplatter(playerAbsX, playerAbsY, depthLevel, dungeonIndex,
  SplatIntensityForDamage(damage, character.MaxHealth), player.Blood.BloodColorPacked)
```

**Blood intensity levels** (from `SplatIntensityForDamage`):
| Damage / MaxHealth | Intensity | Wound Level |
|---|---|---|
| < 10% | 4 particles | Scratch |
| 10–29% | 8 particles | Cut |
| ≥ 30% | 16 particles | DeepWound |

---

### Stage 8 — Floating Damage Text on Player (GraphicsEngine)

**File**: `DungeonGameScene.UpdateMonsters()` (~line 3119)

```
FloatingTextManager.Spawn(
  text: $"-{damage:F0}",
  position: Vector2(Screen.Width * 0.5, Screen.Height * 0.5 - tileSize),
  lifetime: 1.2f,
  driftLeft: false
)
```

**Message output**: `"-N"` (e.g., `"-47"`) centred on screen, drifting right and upward, yellow with black shadow, 1.2s lifetime.

---

### Stage 9 — Player Bleed Tick (CoreGameEngine / GraphicsEngine)

**File**: `DungeonGameScene.UpdateMonsters()` (~line 3126)

```
bleedResult = _playerBleedService.Update(character, deltaTime)
if bleedResult.DeathOccurred:
  character.IsDead = true
  _characterService.SaveCurrentCharacterAsync()
  _characterService.SetCurrentCharacterLocal(null)
  Core.Scene = new GameOverScene(_backToDungeonGen)
  return
```

Also generates player bleeding trail blood splatters at player's world position every 0.25s when `TotalBleedRate > 0`.

**Death from bleed-out triggers the Game Over screen** — a distinct death pathway from `IsLethal`.

---

### Stage 10 — HUD Update (GraphicsEngine)

**File**: `DungeonGameScene.UpdateHudLabels()`

```
UpdateStaminaHud()          // stamina bar
UpdateLifeforceHud()        // life force bar
UpdateEncumbranceHud()      // encumbrance bar
UpdateEssenceHud()          // essence bar
UpdateCharacterAttributesHud()  // strength, dex, etc.
```

Player stats always reflect current `CreatureEntity` state — bars update every frame automatically.

---

### Stage 11 — Death Timer Tick (CoreGameEngine)

**File**: `DungeonGameScene.Update()` (~line 716)

```
if _deathTimerService is not null:
  deltaGameSec = _gameTimeService.DeltaGameTime
  for each monster where DeathState is not null AND !IsDead:
    _deathTimerService.Tick(monster, deltaGameSec)
```

Monsters hit in critical organs (e.g. heart) have a 300-second game-time countdown to death even if `IsLethal` was not immediately triggered.

---

## 5. The 9-Step Damage Pipeline (Shared)

Both attack directions use the identical pipeline. The only difference is which `CreatureEntity` is in `context.Target`.

### Step 1 — Hit Location (`HitLocationStep`)

```
Service: HitLocationService
Input: context.Target.BodyParts (all alive body parts)
Output: report.HitBodyPart

Algorithm: weighted random selection from body part list.
           Parts with higher TargetWeight are hit more often.
           Forced hit location (aimed strike): skips random selection.
```

### Step 2 — Armour Resolution (`ArmourResolutionStep`)

```
Service: ArmourResolutionService
Input: report.HitBodyPart (checks WornItems for armour), context.Damage
Output: report.DamageAfterArmour, report.ArmourBreakEntries

Algorithm: Each armour layer at the hit body part reduces raw damage.
           Armour below durability threshold → added to ArmourBreakEntries.
```

### Step 3 — Wound Severity (`WoundStep`)

```
Service: WoundService
Input: report.DamageAfterArmour, body part properties
Output: report.WoundSeverityResult

Enum values:
  None     — no wound (damage too low)
  Scratch  — minor
  Cut      — significant
  DeepWound — serious
  Severed  — limb severed
```

### Step 4 — Tissue Depth (`TissueDepthStep`)

```
Service: TissueDepthService
Input: report.DamageAfterArmour, report.WoundSeverityResult
Output: report.PenetrationDepthResult (PenetrationDepth enum)
```

### Step 5 — Wound Depth (`WoundDepthStep`)

```
Service: WoundDepthService
Input: report.PenetrationDepthResult, body part organ depth
Output: determines whether depth is sufficient to reach organs
```

### Step 6 — Organ Damage (`OrganDamageStep`)

```
Input: report.HitBodyPart.ChildOrganIds, report.WoundSeverityResult
Output: report.OrgansHit (list of struck organs with damage applied)

Damage multipliers by wound severity:
  Scratch   → 0.1 × organ max health
  Cut       → 0.3 × organ max health
  DeepWound → 0.7 × organ max health
  Severed   → 1.0 × organ max health (organ destroyed)
```

### Step 7 — Injury Effects (`InjuryEffectStep`)

```
Service: InjuryEffectService, IInjuryEffectDefinitionService
Input: context.Target species ID, wound severity, body part type
Output: report.InjuryEffectsTriggered

Loads per-species injury effect definitions from Data/InjuryEffects/*.json
Effects: stagger, slow, bleeding multipliers, etc.
```

### Step 8 — Critical Injury (`CriticalInjuryStep`)

```
Service: CriticalInjuryService, DeathTimerService
Input: report.OrgansHit (checks for vital organs: Brain, Heart)
Output: report.IsLethal, report.DeathTimersStarted

Brain hit → IsLethal = true (instant death)
Heart hit → DeathTimer started: 300-second game-time countdown
Other vital organs → IsLethal = true if organ destroyed
```

### Step 9 — Bleed (`BleedStep`)

```
Input: report.HitBodyPart.ActiveBleedRate
Output: report.BleedRateChange

Applied to the hit body part's BleedRate for the ongoing per-tick bleed drain.
```

---

## 6. Severance Cascade

**Triggered by**: `CombatOutcomeProcessor` when `WoundSeverityResult == Severed && !part.IsSevered`  
**Handled by**: `SeveranceService.ProcessSeverance(target, severedPart, speciesDefinition)`

### Step 1 — Detach Worn Items

```
for each worn item on severedPart:
  if isArmour:
    ScrapEntries.Add(ScrapEntry { ScrapMass = originalMass * 0.5 })
  else:
    SurvivingItems.Add(WornItemSurvivedEntry { ItemId, ItemName })
  EquipService.ForceUnequip(severedPart, itemId)
```

### Step 2 — Destroy Child Organs

```
for each organId in severedPart.ChildOrganIds:
  organ = find in target.BodyParts
  organ.OrganHealth = 0f
  OrganDestroyedEntry {
    TriggersInstantDeath = (organ.PartType == Brain),
    DeathTimerSeconds = (organ.PartType == Heart ? 300.0 : null)
  }
```

### Step 3 — Bleed Spike

```
bleedRate = speciesDefinition.SeveranceBleedRates[severedPart.PartType]
// Applied per-species from species definition data
```

### Step 4 — Create PlacedObject

```
PlacedObject {
  ObjectId = Guid.NewGuid(),
  Category = PlacedObjectCategory.BodyPart,
  Location = PlacedLocationContext.Dungeon,
  Mass = severedPart.Mass,
  DisplayName = "Severed [PartType]",
  IsActive = true,
  SpeciesId = new DefinitionId(target.SpeciesId)
}
```

**Returns**: `SeveranceReport` containing all of the above for VFX bridging.

**VFX bridge** (back in `MonsterService.TryAttackNearest`):
```
limbInfo = severanceReport.ToSeveredLimbInfo(damage)
monster.InjectSeveredPart(limbInfo)   // stored for scene to collect next frame
PlacedObjectSink.Add(severanceReport.CreatedPlacedObject)
```

**VFX display** (in `DungeonGameScene.TryPlayerAttackMonster`):
```
SeveredLimbManager.Spawn(screenX, screenY, partType, mass, damage, dirX, dirY, ...)
FloatingTextManager.Spawn("[PARTNAME] severed!", screenPos - 20px, lifetime=1.5)
```

---

## 7. Post-Combat Visual and Audio Effects

### Floating Text Summary

| Event | Text | Position | Lifetime | Drift |
|---|---|---|---|---|
| Player hits monster | `"Hit! -N"` | Monster screen position | 1.2s | Alternating L/R |
| Player misses | `"Miss!"` | Monster screen position | 1.0s | Alternating L/R |
| Monster hits player | `"-N"` | Screen centre (50%, 50% - tileSize) | 1.2s | Right |
| Limb severed | `"[PART] severed!"` | Monster pos - 20px | 1.5s | Alternating L/R |
| Corpse hit | `"Hit corpse! -N"` | Corpse screen position | 1.2s | Alternating L/R |
| Corpse destroyed | `"Corpse destroyed!"` | Corpse screen position | 1.2s | Alternating L/R |
| Resources dropped | `"+N resources dropped!"` | Corpse pos - tileSize/2 | 1.5s | Alternating L/R |

### Sound Events Summary

| Event | Sound ID | Positional |
|---|---|---|
| Player clicks to attack | `PlayerSwing` | No (global) |
| Player attack misses all targets | `WeaponMiss` | No |
| Any attack hits any target | `WeaponHit` | Yes (at target world pos) |
| Monster successfully deals damage | `MonsterSwing` + `PlayerDamage` | MonsterSwing=Yes, PlayerDamage=No |
| Monster takes damage | `MonsterDamage` | Yes (at monster world pos) |

### Blood Splatter

- Created by `MonsterService.AddBloodSplatter()` at: monster hit, player hit, bleeding trail (every 0.25s)
- Stored as `BloodSplatter` entries in `MonsterService._bloodSplatters`
- Persistent for the duration of the session (no decay)
- Rendered by `DungeonTileRenderer` / `MonsterRenderer` per depth level + dungeon index filter

### Severed Limb VFX

- Managed by `SeveredLimbManager`
- Spawned as projectile from player toward monster on severance
- Rendered screen-space as an arc/trajectory
- Land position stored as `DroppedLimb` and rendered on the dungeon floor
- Can be right-click picked up by player via `ItemPickupHandler.TryPickupDroppedLimb()`

---

## 8. Architecture Diagram (Mermaid)

```mermaid
graph TB
    subgraph GraphicsEngine["GraphicsEngine (MonoGame/Nez)"]
        DGS["DungeonGameScene\n(frame loop, 3326 lines)"]
        DR["DungeonRenderer\n(Nez Renderer)"]
        MR["MonsterRenderer\n(species sprites, health bars)"]
        FTM["FloatingTextManager\n(damage numbers)"]
        SLM["SeveredLimbManager\n(limb VFX)"]
        SAS["SwingAnimState\n(player swing arc)"]
        SS["SoundService\n(Play / PlayAt)"]
        DTR["DungeonTileRenderer\n(tiles, blood, sprites)"]
        CBR["CharacterBodyRenderer\n(layered body part sprites)"]
        IPH["ItemPickupHandler\n(right-click loot)"]
        MSH["MiningSwingHandler\n(dig/attack input)"]
    end

    subgraph CoreCombat["CoreGameEngine — Combat"]
        CS["CombatService\n(thin orchestrator)"]
        DPS["DamagePipelineService\n(9-step pipeline)"]
        COP["CombatOutcomeProcessor\n(side effects)"]
        DR2["DamageReport\n(pooled value object)"]
        POOL["DamageReportPool\n(object pool)"]
        SEV["SeveranceService\n(4-step cascade)"]
        AT["AttackDefinition"]
        CT["CombatTarget"]
        CSrc["CombatSource"]
        PC["PipelineContext"]
    end

    subgraph PipelineSteps["CoreGameEngine — Pipeline Steps"]
        S1["1: HitLocationStep"]
        S2["2: ArmourResolutionStep"]
        S3["3: WoundStep"]
        S4["4: TissueDepthStep"]
        S5["5: WoundDepthStep"]
        S6["6: OrganDamageStep"]
        S7["7: InjuryEffectStep"]
        S8["8: CriticalInjuryStep"]
        S9["9: BleedStep"]
    end

    subgraph CoreMonsters["CoreGameEngine — Monster System"]
        MSvc["MonsterService\n(orchestrator, spawner, blood)"]
        MAI["MonsterAI\n(static, 7-state machine)"]
        MI["MonsterInstance\n(per-monster state)"]
        MSP["MonsterSpawner\n(budget spawning)"]
        COL["CollisionService\n(push resolution)"]
        AStar["AStarPathfinder"]
        BS["BleedService\n(per-tick drain)"]
        DTS["DeathTimerService\n(vital organ countdowns)"]
    end

    subgraph CoreSupport["CoreGameEngine — Support Services"]
        HLS["HitLocationService"]
        WS["WoundService"]
        ARS["ArmourResolutionService"]
        TDS["TissueDepthService"]
        WDS["WoundDepthService"]
        IES["InjuryEffectService"]
        IEDS["InjuryEffectDefinitionService"]
        CIS["CriticalInjuryService"]
        EQS["EquipService"]
        SDS["SpeciesDefinitionService"]
        SDST["SpeciesDefinitionStore"]
        GTS["GameTimeService"]
    end

    subgraph CoreEntities["CoreGameEngine — Entities"]
        CE["CreatureEntity\n(base: IsDead, Health, BodyParts, Blood)"]
        BPC["BodyPartComponent\n(part type, health, armour, bleed rate)"]
    end

    %% GraphicsEngine internal
    DGS --> DR
    DGS --> MR
    DGS --> FTM
    DGS --> SLM
    DGS --> SAS
    DGS --> SS
    DGS --> IPH
    DGS --> MSH
    DR --> DTR
    MR --> CBR
    DTR --> CBR

    %% Scene to Core bridge (P→M)
    DGS -->|"TryPlayerAttackMonster(damage)"| MSvc
    MSvc -->|"TryAttackNearest()"| CS
    CS -->|"ResolveCombat(target, source)"| DPS
    CS --> COP
    COP -->|"ProcessSeverance()"| SEV
    SEV --> EQS

    %% Scene to Core bridge (M→P)
    DGS -->|"Update(deltaTime)"| MSvc
    MSvc -->|"Update() → attackers list"| DGS
    DGS -->|"ResolveCombat(player target)"| CS

    %% Pipeline internals
    DPS --> S1 --> S2 --> S3 --> S4 --> S5 --> S6 --> S7 --> S8 --> S9
    S1 --> HLS
    S2 --> ARS
    S3 --> WS
    S4 --> TDS
    S5 --> WDS
    S7 --> IES
    S7 --> IEDS
    S8 --> CIS
    S8 --> DTS
    DPS --> POOL
    DPS --> DR2

    %% Monster AI
    MSvc --> MAI
    MSvc --> MI
    MSvc --> MSP
    MSvc --> COL
    MSvc --> BS
    MAI --> AStar

    %% Species data
    CS --> SDS
    SEV --> SDS
    SDST --> SDS

    %% Entities
    MI -.->|"is a"| CE
    CE --> BPC

    %% GFX response
    DGS --> FTM
    DGS --> SLM
    DGS --> SS
```

---

## 9. Data Flow Diagram — Player → Monster (Mermaid)

```mermaid
flowchart TD
    A([Player Left-Clicks]) --> B{Mouse over HUD?}
    B -->|Yes| Z1([Ignore])
    B -->|No| C[Compute damage\nBaseDamage × InjuryMultiplier]
    C --> D[Play PlayerSwing sound]
    D --> E[Activate SwingAnimState]
    E --> F[TryPlayerAttackMonster\nDungeonGameScene]

    F --> G[Compute playerAbsX/Y/Z\nfrom segment + player local pos]
    G --> H[Resolve depthLevel\nfrom DungeonLayout]
    H --> I[MonsterService.TryPlayerAttackMonster\ncoreGameEngine]

    I --> J[LOS door-block check\nMonsterAI.IsLosBlocked]
    J -->|Blocked| Z2([return null — no attack])
    J -->|Clear| K[TryAttackNearest\nfind monster within 2.0 tiles\nsame depth level]

    K --> L{Monster found?}
    L -->|No| Z3([return null])
    L -->|Yes| M[Hit/miss roll\n0.70 + playerDex - monsterDex × 0.02\nclamped 0.25–0.95]

    M -->|Miss| N[return monster, Dealt=0.0]
    M -->|Hit| O[Build AttackDefinition\nRawDamage, StrikeIntensity\nWeaponType=Blunt]

    O --> P[Build CombatTarget\nTarget = MonsterInstance]
    P --> Q[Build CombatSource\nFromCreature default, Player]
    Q --> R[CombatService.ResolveCombat]

    R --> R1[DamagePipeline\n.ResolveDamage]

    R1 --> S1P[Step 1: HitLocationStep\nSelect body part by weight]
    S1P --> S2P[Step 2: ArmourResolutionStep\nReduce damage through armour]
    S2P --> S3P[Step 3: WoundStep\nScratch / Cut / DeepWound / Severed]
    S3P --> S4P[Step 4: TissueDepthStep\nPenetration depth]
    S4P --> S5P[Step 5: WoundDepthStep\nOrgan reachability]
    S5P --> S6P[Step 6: OrganDamageStep\nApply 0.1/0.3/0.7/1.0 × organ health]
    S6P --> S7P[Step 7: InjuryEffectStep\nTrigger species injury effects]
    S7P --> S8P[Step 8: CriticalInjuryStep\nCheck brain/heart → IsLethal / DeathTimer]
    S8P --> S9P[Step 9: BleedStep\nSet BleedRateChange]
    S9P --> R2[return DamageReport]

    R2 --> R3[CombatOutcomeProcessor\n.ProcessOutcome]
    R3 --> R4{HitBodyPart == null?}
    R4 -->|Yes| Z4([return null])
    R4 -->|No| R5[ApplyArmourDurability]

    R5 --> R6{IsLethal?}
    R6 -->|Yes| R7[monster.IsDead = true\nmonster.IsActive = false\nmonster.Health = 0\nmonster.DeathState set]
    R6 -->|No| R8{WoundSeverity == Severed?}
    R7 --> R8

    R8 -->|No| R9[return null SeveranceReport]
    R8 -->|Yes| R10[SeveranceService\n.ProcessSeverance]

    R10 --> R10A[Step 1: DetachWornItems\narmour→scrap, jewellery→survives]
    R10A --> R10B[Step 2: DestroyChildOrgans\nbrain=instant death, heart=300s timer]
    R10B --> R10C[Step 3: ApplyBleedSpike\nspecies SeveranceBleedRates lookup]
    R10C --> R10D[Step 4: CreatePlacedObject\nCategory=BodyPart]
    R10D --> R9S[return SeveranceReport]

    R9S --> R11[DamageReportPool.Return\nrecycles DamageReport]
    R9 --> R11

    R11 --> T{Dealt > 0?}
    N --> T

    T -->|Dealt == 0 Miss| U[Spawn Miss! floating text\nat monster screen position\n1.0s lifetime]
    T -->|Dealt > 0 Hit| V[Sync IsDead → State=Dead\nif monster just died]

    V --> W[Apply monster knockback\nKnockbackDistance = 0.3 tiles]
    W --> X[Add blood splatter\nat monster world position\nSplatIntensity by damage/MaxHealth]
    X --> Y[return AttackMonsterResult\nMonster, Dealt, WorldX, WorldY, SeveredParts]

    Y --> AA[Convert world pos → screen pos]
    AA --> AB[Play WeaponHit sound\nPositional at monster]
    AB --> AC[Play MonsterDamage sound\nPositional at monster]
    AC --> AD[Spawn Hit! -N floating text\nat monster screen pos\n1.2s lifetime]

    AD --> AE{SeveredParts?}
    AE -->|No| AF([Done])
    AE -->|Yes| AG[For each severed limb:\nSeveredLimbManager.Spawn\nprojectile VFX]
    AG --> AH[Spawn PARTNAME severed!\nfloating text\n1.5s lifetime]
    AH --> AF

    U --> AF

    subgraph NextFrame["Next Frame — Death → Corpse Transition"]
        NF1[MonsterService.Update Phase 4]
        NF2[FindCorpsePlacement\nstack up to 3, slide if full]
        NF3[Set DeathState on monster]
        NF4[Drop MainHandItem]
        NF5{Boss?}
        NF6[Fire DungeonObjectiveCompleted event]
        NF7[Move monster → _deadMonsters]
        NF1 --> NF2 --> NF3 --> NF4 --> NF5
        NF5 -->|Yes| NF6 --> NF7
        NF5 -->|No| NF7
    end
```

---

## 10. Data Flow Diagram — Monster → Player (Mermaid)

```mermaid
flowchart TD
    A([MonsterService.Update\ncalled every frame]) --> B[Phase 1: Simulation Tiers\nDormant / Reduced / Full\nby distance to player]

    B --> C[Phase 2: Per-frame movement\nMonsterAI.UpdateMovement for each alive monster]

    C --> C1[Regen stamina and health\nper deltaTime]
    C1 --> C2{Behavior == Attack\nAND DepthLevel matches\nAND SwingTimer ≤ 0\nAND stamina ≥ 10?}

    C2 -->|No| C3[Path-following locomotion\nLerp facing, advance position\nstamina drain for movement]
    C3 --> D[Phase 3 at 10Hz:\nMonsterAI.UpdateDecisions]

    C2 -->|Yes| C4{IsAllyBlocking?\nIsDoorBlockingAttack?}
    C4 -->|Yes| C3
    C4 -->|No| C5[Set SwingTimer = 0.25s\nDrain 10 stamina\nreturn wantsAttack=true]

    C5 --> E[Hit/miss roll\n0.70 + monsterDex - playerDex × 0.02\nclamped 0.25–0.95]
    E -->|Miss| E1([monster not added\nto attackers list])
    E -->|Hit| E2[Add monster to attackers list]

    D --> D1[CanSee LOS raycast\nvisionRange, visionArcDegrees]
    D1 --> D2[State machine transitions\nIdle Wander Chase Attack\nCombatRecovery Search Return]
    D2 --> D3[A* repath if in Chase\nevery 0.5s]
    D3 --> D4[CollisionService\nmonster–monster, monster–corpse\nmonster–door resolution]

    E2 --> F[DungeonGameScene\nreceives attackers list]

    F --> G[For each attacker:\nComputeAttackDamage\nmonster weapon stats or BaseDamage]

    G --> H[Build AttackDefinition\nRawDamage = computed damage\nWeaponSurfaceHardness = attacker.SurfaceHardness\nWeaponType = Blunt]

    H --> I[Build CombatTarget\nTarget = player CreatureEntity]
    I --> J[Build CombatSource\nFromCreature attacker.Id, attacker.Name]

    J --> K[CombatService.ResolveCombat\nsame orchestrator as P→M]

    K --> K1[DamagePipeline.ResolveDamage\nTarget = player character]

    K1 --> S1M[Step 1: HitLocationStep\nSelect player body part by weight]
    S1M --> S2M[Step 2: ArmourResolutionStep\nPlayer armour at hit location]
    S2M --> S3M[Step 3: WoundStep\nScratch / Cut / DeepWound / Severed]
    S3M --> S4M[Step 4: TissueDepthStep]
    S4M --> S5M[Step 5: WoundDepthStep]
    S5M --> S6M[Step 6: OrganDamageStep\nApply to player organs]
    S6M --> S7M[Step 7: InjuryEffectStep\nPlayer species injury effects]
    S7M --> S8M[Step 8: CriticalInjuryStep\nIsLethal check on player]
    S8M --> S9M[Step 9: BleedStep\nPlayer BleedRateChange]
    S9M --> K2[return DamageReport]

    K2 --> K3[CombatOutcomeProcessor\n.ProcessOutcome on player]

    K3 --> K4{IsLethal?}
    K4 -->|Yes| K5[player.IsDead = true\nplayer.IsActive = false\nplayer.Health = 0\nDeathState = Killed by MonsterName]
    K4 -->|No| K6{WoundSeverity == Severed?}
    K5 --> K6

    K6 -->|No| K7[return null SeveranceReport]
    K6 -->|Yes| K8[SeveranceService\n.ProcessSeverance on player]
    K8 --> K8A[Detach worn items from severed part]
    K8A --> K8B[Destroy child organs]
    K8B --> K8C[Apply bleed spike]
    K8C --> K8D[Create PlacedObject\nSevered player limb in world]
    K8D --> K7S[return SeveranceReport]

    K7S --> K9[DamageReportPool.Return]
    K7 --> K9

    K9 --> L[if SeveranceReport.CreatedPlacedObject:\n  digState.PlacedObjects.Add]

    L --> M[Play MonsterSwing sound\nPositional at monster position]
    M --> N[Play WeaponHit sound\nGlobal]
    N --> O[Play PlayerDamage sound\nGlobal]

    O --> P[Compute knockback direction\nnormalize player - monster\n× KnockbackDistance 0.3 tiles]
    P --> Q{New position walkable?}
    Q -->|Yes| R[player.X = newX\nplayer.Y = newY]
    Q -->|No| S[No knockback applied]

    R --> T[AddBloodSplatter\nat player absolute world position\nSplatIntensity by damage/MaxHealth]
    S --> T

    T --> U[FloatingTextManager.Spawn\ntext: -N\nposition: screen centre - tileSize\nlifetime 1.2s, drift right]

    U --> V[Phase 3b: Per-frame bleed tick\nBleedService.Update player]

    V --> W{DeathOccurred from bleed?}
    W -->|No| X[Player bleeding trail:\nAddBloodSplatter at player pos\nevery 0.25s if bleedRate > 0]
    W -->|Yes| Y[player.IsDead = true\nSaveCurrentCharacterAsync\nCore.Scene = GameOverScene]

    X --> Z[HUD update:\nUpdateStaminaHud\nUpdateLifeforceHud\netc. — every frame]

    Z --> AA[DeathTimerService.Tick\nadvance vital organ countdowns\non all monsters per game-second]

    AA --> AB[CorpseDecayService.Update\nadvance decay stages on corpses]

    AB --> AC([Frame complete\nRender → next frame])

    subgraph IsLethalDeath["Instant Death from IsLethal"]
        ID1[GameOverScene shown\ncharacter.IsDead=true\ncharacter saved async]
    end

    K5 -.-> ID1

    subgraph BleedDeath["Bleed-Out Death"]
        BD1[GameOverScene shown\ncharacter.IsDead=true\ncharacter saved async]
    end

    Y -.-> BD1
```

---

*End of document. All information derived directly from source code on branch `ImplementCrafting`.*
