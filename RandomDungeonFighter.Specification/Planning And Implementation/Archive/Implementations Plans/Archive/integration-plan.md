# Integration Plan: Wiring New Architecture into Existing Runtime

> **Status: ALL PHASES COMPLETE** ✅
> Phases A, B, C, D, E all implemented. See individual sections for detail.

## Answers to Pre-Implementation Questions

**Q1 (Service injection into CreatureEntity) = A: Static/singleton pattern**
- `CreatureEntity.SetPipelineService(DamagePipelineService)` called once at startup
- Preserves `ApplyDamage(double)` external interface

**Q2 (MonsterService routing) = B: Rewire to CombatService directly**
- Full pipeline with attribution from the start
- MonsterService calls `CombatService.ResolveCombat` instead of `monster.ApplyDamage(damage)`

**Q3 (CorpseEntity migration) = A: Migrate all callers in one phase**

**Q4 (Phase ordering) = As proposed: A -> B -> C -> D -> E**

**Q5 (Testing) = Get it working first, add unit tests after**

---

## Phase A: Combat Pipeline Wiring

### A.1 — Instantiate all combat services in DungeonGameScene constructor

**File:** `RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`

**Steps:**
1. Add private fields for the full service chain:
   - `GameTimeService _gameTimeService`
   - `HitLocationService _hitLocationService`  
   - `WoundService _woundService`
   - `InjuryEffectService _injuryEffectService`
   - `CriticalInjuryService _criticalInjuryService`
   - `DamagePipelineService _damagePipelineService`
   - `SeveranceService _severanceService`
   - `CombatOutcomeProcessor _combatOutcomeProcessor`
   - `CombatService _combatService`
2. In the constructor (around line 330-362), create each service in dependency order
3. The existing `_equipService` field is already instantiated — pass it to `CombatOutcomeProcessor`

**Dependencies to resolve:**
- `DamagePipelineService` constructor needs: HitLocationService, WoundService, InjuryEffectService, CriticalInjuryService, DamageReportPool, and config objects (PipelineStepConfig, TissueDepthService, WoundDepthService)
- `CombatOutcomeProcessor` constructor needs: SeveranceService, EquipService
- `CombatService` constructor needs: DamagePipelineService, CombatOutcomeProcessor, Random

### A.2 — Wire static pipeline into CreatureEntity

**File:** `RandomDungeonFighter.CoreGameEngine\Physical\CreatureEntity.cs`

**Steps:**
1. Add a static field: `private static DamagePipelineService? s_pipelineService;`
2. Add a static setter: `public static void SetPipelineService(DamagePipelineService service)`
3. Remove static fields `s_hitLocationService` and `s_woundService` (lines 477-478)
4. Remove static field `s_hitRng` (line 474)
5. Rewrite `ApplyDamage(double amount)` (lines 502-553) to:
   - If `s_pipelineService` is set and body parts exist: create a `DamagePacket` from the raw amount, call `s_pipelineService.ResolveDamage()`, process the returned `DamageReport` to update health/blood/wounds/severing
   - If no pipeline service set: fall back to old inline logic (safety net during transition)
   - The `_recentlySeveredParts` tracking should read from the `DamageReport`/`SeveranceReport` instead of inline logic
6. Override `ApplyDamage(DamagePacket packet)` from IDamageable to route structured damage packets directly

**Key insight from spec (line 1326-1327):** "The current inline ApplyDamage method delegates to DamagePipelineService.ResolveDamage. This keeps the same external interface while routing through the full pipeline internally."

### A.3 — Call `CreatureEntity.SetPipelineService()` at startup

**File:** `RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`

**Steps:**
1. After constructing `_damagePipelineService` in the constructor, call `CreatureEntity.SetPipelineService(_damagePipelineService)`
2. This ensures all CreatureEntity instances (player + monsters) route through the pipeline

### A.4 — Rewire MonsterService to use CombatService

**File:** `RandomDungeonFighter.CoreGameEngine\Monsters\MonsterService.cs`

**Steps:**
1. Add `CombatService` as a constructor parameter / field
2. In `TryAttackNearest` (around line 543-577):
   - Replace `monster.ApplyDamage(damage)` with `CombatService.ResolveCombat(target, source)`
   - Construct `CombatTarget` from the monster's body (CreatureEntity, AttackDefinition)
   - Construct `CombatSource` with appropriate attribution
   - Map the returned `SeveranceReport?` to the existing `SeveredLimbInfo` list for VFX compatibility
3. In `TryPlayerAttackMonster` (around line 942-992):
   - Same pattern: construct CombatTarget + CombatSource, call CombatService
   - Bridge SeveranceReport -> SeveredLimbInfo for VFX
4. In monster-attacks-player flow (returns attackers list that DungeonGameScene processes at line 2982):
   - The attacker list currently just returns monster references; DungeonGameScene calls `character.ApplyDamage(damage)` 
   - Change to: MonsterService calls `CombatService.ResolveCombat` for each attacker
   - Or: pass `CombatService` to DungeonGameScene and call it there

### A.5 — Bridge SeveranceReport to SeveredLimbInfo for VFX

**File:** `RandomDungeonFighter.CoreGameEngine\Combat\SeveranceReport.cs` (add extension method)  
**Or:** New file / existing file with a static mapping method

**Steps:**
1. Add a `ToSeveredLimbInfo()` method on `SeveranceReport` that maps to `SeveredLimbInfo(PartType, Mass, DamageDealt)`
2. Update `DungeonGameScene.TryPlayerAttackMonster` (line 3084+) to use the bridge
3. The existing VFX code (limb projectiles, blood splatters) continues working via the mapped SeveredLimbInfo

### A.6 — Verify armour now has effect

**Validation:**
- MonsterArmourGenerator already equips armour on monsters (wired)
- ArmourResolutionStep in the pipeline reads WornItems from body parts
- After A.1-A.4, attacks go through the pipeline, which includes ArmourResolutionStep
- Armour should now reduce damage
- Test: attack an armoured monster and confirm reduced damage vs unarmoured

---

## Phase B: GameTimeService Wiring

### B.1 — Instantiate and tick GameTimeService

**File:** `RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`

**Steps:**
1. `_gameTimeService` already added in A.1
2. In `Update()` method (around line 449), add: `_gameTimeService.Update(Time.DeltaTime)` (or equivalent delta source)
3. This should be early in the Update method, before any game logic that depends on game time

### B.2 — Pass GameTimeService to time-dependent services

**Steps:**
1. Pass to `DeathTimerService` if/when it's wired
2. Pass to `CorpseDecayService` when Phase D wires it
3. Available for `DeathState.DeathGameTime` population when creatures die

---

## Phase C: CorpseEntity Elimination

### C.1 — Audit all CorpseEntity references

**Action:** Find all usages of `CorpseEntity` across the entire codebase

**Expected locations:**
- `MonsterService.cs` — corpse creation on monster death, corpse management lists, `TryPlayerAttackCorpse`
- `DungeonGameScene.cs` — `TryPlayerAttackCorpse`, corpse rendering, corpse interaction
- `WorldEntity.cs` (Monsters namespace) — CorpseEntity class definition
- Persistence DTOs — any CorpseEntityDto
- Save/Load code

### C.2 — Add corpse-equivalent properties to MonsterInstance / CreatureEntity

**File:** `RandomDungeonFighter.CoreGameEngine\Monsters\MonsterInstance.cs` and/or `CreatureEntity.cs`

**Steps:**
1. `MonsterInstance` already has `DeadSpritePath`, `LootMaterialId`, `LootCount` — these stay
2. `CreatureEntity` already has `DeathState` (nullable) — this gets populated on death
3. Add `StackHeight` tracking — either on `DeathState` or managed by `MonsterService`
4. `CarriedItemIds` → already available via `OwnedItemIds` on `CreatureEntity`
5. `CarriedChunks` → already available via `ResourceChunks` on `CreatureEntity`
6. `CorpseHealth` → use existing Health system (blood-based or direct)
7. `HitCount` → can derive from body part wound counts, or add a simple counter to `DeathState`
8. `Age` → derive from `GameTimeService.TotalGameSeconds - DeathState.DeathGameTime`
9. `BloodColorPacked` → already on `BloodState` and `DeathState`
10. `FacingAngle` → already `WorldEntity.Rotation` / `DeathState.FacingAngleAtDeath`

### C.3 — Change monster death flow in MonsterService

**File:** `RandomDungeonFighter.CoreGameEngine\Monsters\MonsterService.cs`

**Steps:**
1. When a monster dies (currently creates a CorpseEntity and removes the MonsterInstance):
   - Instead: set `MonsterInstance.DeathState = new DeathState { IsDead = true, DeathGameTime = gameTimeService.TotalGameSeconds, ... }`
   - Set `MonsterInstance.IsDead = true`
   - Move the MonsterInstance from the active list to a dead-monsters list (or keep in same list, filter by IsDead)
   - Do NOT create a CorpseEntity
2. Transfer loot: items already on the MonsterInstance via OwnedItemIds — no transfer needed
3. Transfer carried chunks: already on CreatureEntity via ResourceChunks — no transfer needed

### C.4 — Migrate MonsterService.TryPlayerAttackCorpse

**File:** `RandomDungeonFighter.CoreGameEngine\Monsters\MonsterService.cs`

**Steps:**
1. Change from operating on `CorpseEntity` to operating on dead `MonsterInstance` (check `DeathState.IsDead`)
2. Attacking a dead creature routes through the same combat pipeline (Phase A already handles this — `ApplyDamage` still works on dead creatures if `IsTargetable` is adjusted)
3. Adjust `IsTargetable` on CreatureEntity: dead creatures should be targetable (for hitting corpses) but with different logic — may need a `IsCorpseTargetable` concept or adjust the base `IsTargetable`
4. Corpse destruction (health reaches zero) → set `IsActive = false`, spawn loot

### C.5 — Migrate DungeonGameScene corpse handling

**File:** `RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`

**Steps:**
1. `TryPlayerAttackCorpse` (line 3161+) — change from CorpseEntity to dead MonsterInstance
2. Corpse rendering code — change from reading CorpseEntity.DeadSpritePath to MonsterInstance.DeadSpritePath
3. Corpse interaction (right-click to loot) — read from MonsterInstance.OwnedItemIds / ResourceChunks
4. Blood splatter on corpse hit — use MonsterInstance.BloodState.BloodColorPacked or DeathState.BloodColorPacked
5. Corpse stacking logic — maintain on the dead-monsters list or MonsterService

### C.6 — Migrate persistence (save/load)

**Steps:**
1. Dead monsters are now just MonsterInstance entries with DeathState populated
2. Update save serialization to include DeathState on monsters
3. Remove any CorpseEntityDto from DTOs
4. Update load deserialization to restore dead MonsterInstance entries
5. Handle save migration: old saves with CorpseEntity data need conversion

### C.7 — Delete CorpseEntity

**File:** `RandomDungeonFighter.CoreGameEngine\Monsters\WorldEntity.cs`

**Steps:**
1. Remove the `CorpseEntity` class (lines 63-158)
2. The old `DroppedItemEntity` in the same file (Monsters ns, lines 160-180) should also be evaluated — if the new `WorldObjects.DroppedItemEntity` fully replaces it, remove it too
3. Remove `WorldEntityKind` enum if no longer needed
4. Keep `BloodSplatter` — it's a rendering concern, not duplicated

---

## Phase D: Remaining Service Wiring

### D.1 — Wire CorpseDecayService

**File:** `RandomDungeonFighter.CoreGameEngine\Services\CorpseDecayService.cs` + DungeonGameScene

**Steps:**
1. Instantiate `CorpseDecayService` in DungeonGameScene (needs GameTimeService, CorpseSettings)
2. Call `CorpseDecayService.Update()` each frame with dead creatures list
3. This advances DecayStage on DeathState (Fresh -> Rotten -> Skeleton)

### D.2 — Wire DeathTimerService

**File:** `RandomDungeonFighter.CoreGameEngine\Combat\DeathTimerService.cs` + DungeonGameScene

**Steps:**
1. Instantiate `DeathTimerService` in DungeonGameScene
2. Call in Update loop — advances death timers on creatures with critical organ damage
3. When timer expires, creature dies

### D.3 — Wire ScrapCleanupService

**File:** `RandomDungeonFighter.CoreGameEngine\Items\Processing\ScrapCleanupService.cs` + DungeonGameScene

**Steps:**
1. Instantiate and call in Update loop
2. Removes expired scrap from the floor
3. Needs GameTimeService for age tracking

### D.4 — Wire PlacedPickupService and PlacedExamineService

**Files:** `RandomDungeonFighter.CoreGameEngine\Services\PlacedPickupService.cs`, `PlacedExamineService.cs`

**Steps:**
1. These handle player interaction with PlacedObject instances
2. Wire into the player interaction flow in DungeonGameScene
3. May depend on Phase C completion (dead creature items become placed items when dropped)

### D.5 — Wire InjuryEffectService stat application ✅

**File:** `RandomDungeonFighter.CoreGameEngine\Combat\Injuries\InjuryEffectService.cs`

**Steps:**
1. ✅ Already consumed by the pipeline (Phase A) as a pipeline step
2. ✅ `_injuryEffectService` and `_injuryDefService` stored as fields on `DungeonGameScene`; passed into `GameSessionController` via new optional constructor params
3. ✅ `GetPlayerInjurySpeedMultiplier()` added to `GameSessionController` — calls `ComputeEffects` and returns `SpeedMultiplier`; multiplied into `effectiveSpeed` in both surface and underground movement paths
4. ✅ `GetPlayerInjuryAttackSpeedMultiplier()` (public) added to `GameSessionController` — returns `AttackSpeedMultiplier`; applied to player `BaseDamage` at the left-click attack site in `DungeonGameScene`

---

## Phase E: Cleanup

### E.1 — Remove old static services from CreatureEntity
- Remove `s_hitLocationService`, `s_woundService`, `s_hitRng` (already done in A.2 but verify no other references)

### E.2 — Remove old DroppedItemEntity (Monsters namespace)
- `RandomDungeonFighter.CoreGameEngine\Monsters\WorldEntity.cs` lines 160-180
- Verify no callers reference `RandomDungeonFighter.CoreGameEngine.Monsters.DroppedItemEntity`

### E.3 — Remove WorldEntityKind enum
- Only used by old CorpseEntity and old DroppedItemEntity
- Remove after C.7 and E.2

### E.4 — Remove CorpseEntityDto
- Search for and remove any persistence DTO class for corpses
- Update save document models

### E.5 — Verify no dead code paths remain
- Search for any remaining references to removed types
- Clean up unused using statements

### E.6 — Build and runtime verification
- Full build verification
- Manual gameplay test: attack monsters, verify armour works, wounds apply, severing occurs, corpses persist as dead monsters, looting works

---

## Risk Assessment

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| ApplyDamage fallback path masks pipeline bugs | Medium | High | Add logging when fallback is hit; remove fallback after verification |
| Monster death flow breaks corpse rendering | Medium | High | Phase C.5 must update all rendering paths before deleting CorpseEntity |
| Save game migration breaks existing saves | Medium | Medium | Add migration code in C.6; test with existing save files |
| Pipeline damage values differ from old inline logic | Medium | Medium | Log both old and new values during transition; tune pipeline if needed |
| Monster-attacks-player flow breaks | Low | High | Phase A.4 must handle both directions; test AI combat thoroughly |

---

## Dependency Graph

```
A.1 (instantiate services)
 ├── A.2 (wire pipeline into CreatureEntity) 
 │    └── A.3 (call SetPipelineService at startup)
 ├── A.4 (rewire MonsterService) ← depends on A.1, A.2
 │    └── A.5 (bridge SeveranceReport → SeveredLimbInfo) ← depends on A.4
 └── A.6 (verify armour works) ← depends on A.1-A.5

B.1 (tick GameTimeService) ← depends on A.1
 └── B.2 (pass to time-dependent services)

C.1 (audit CorpseEntity refs) ← can start anytime
 ├── C.2 (add corpse properties)
 ├── C.3 (change death flow) ← depends on B.1 (needs GameTimeService)
 ├── C.4 (migrate TryPlayerAttackCorpse)
 ├── C.5 (migrate DungeonGameScene rendering)
 ├── C.6 (migrate persistence) ← depends on C.2, C.3
 └── C.7 (delete CorpseEntity) ← depends on C.1-C.6

D.* (remaining services) ← depends on B.1, C.7
E.* (cleanup) ← depends on all above
```
