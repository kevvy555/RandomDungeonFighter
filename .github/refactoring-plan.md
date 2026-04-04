# DungeonGameScene Refactoring Plan

**Target file:** `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs`  
**Starting line count:** ~5,500 lines  
**Rule:** Build must pass after every phase. No partial classes.

---

## Background

`DungeonGameScene` is a God class (~5,500 lines) that handles rendering, input,
combat, HUD, sound, monster management, and session persistence. Prior sessions
removed dead code and extracted helper methods and `FloatingTextManager`. This
plan covers the remaining work in priority order.

---

## Phase 3 — Core Layer Migration (highest value)

The Core layer already has `IStaminaService`, `ILifeforceService`, `MonsterService`,
and `CombatDamageService` fully implemented. The scene duplicates or bypasses them.

### Phase 3A — Wire regen to existing Core services ✅ Ready

| What | Scene method | Core target | Action |
|---|---|---|---|
| Stamina regen | `RegenerateStamina()` (~10 lines) | `IStaminaService.Regenerate()` | Delete method, replace 1 call site |
| Lifeforce regen | `RegenerateLifeforce()` (~5 lines) | `character.RegenerateLifeforceFromEssence()` | Method already correct — just inline it |

`RegenerateStamina` re-implements `StaminaService.Regenerate()` manually.
The fix is to delete both wrapper methods and call Core directly at the two
call sites in `Update()` (lines ~716–719).

**Files changed:** `DungeonGameScene.cs` only  
**Risk:** Very low

---

### Phase 3B — Move `PersistMonstersToDigState` to `MonsterService`

The scene manually iterates `_monsterService.Monsters/Corpses/DroppedItems` and
copies them into `CelestialBodyState`. This is pure session state management with
no rendering dependency.

**New API on `MonsterService`:**
```csharp
public void PersistToDigState(CelestialBodyState digState)
```

The scene call becomes:
```csharp
_monsterService.PersistToDigState(_sessionController.CurrentDigState!);
```

**Files changed:** `MonsterService.cs`, `DungeonGameScene.cs`  
**Risk:** Low

---

### Phase 3C — Move `ComputeMonsterAttackDamage` to `MonsterService`

Pure combat math — calls `_combatDamage.ComputeSwingDamage(weapon, wielder)`.
No rendering dependency.

**New API on `MonsterService`:**
```csharp
public double ComputeAttackDamage(MonsterInstance attacker, CombatDamageService combatDamage)
```

Called from `UpdateMonsters()` as:
```csharp
var damage = _monsterService.ComputeAttackDamage(attacker, _combatDamage!);
```

**Files changed:** `MonsterService.cs`, `DungeonGameScene.cs`  
**Risk:** Low

---

### Phase 3D — Split `TryPlayerAttackMonster` / `TryPlayerAttackCorpse`

These methods are currently mixed: the attack logic delegates to
`_monsterService.TryAttackNearest()` (already Core), but the scene layers on
sound, knockback, blood splatter, and floating text.

**Pattern:** Core already returns the result; scene adds presentation.

The scene methods can be simplified from ~60 lines each to ~20 lines each by
inlining the already-delegated Core call and removing the scaffolding around it.
No new Core API is needed — `TryAttackNearest` already exists.

The LOS door-block check, knockback, sound, and floating text stay in the scene.

**Files changed:** `DungeonGameScene.cs` only (inline cleanup)  
**Risk:** Low-medium (touch combat path)

---

### Phase 3E — Move `SpawnKeysForLevel` + `RestoreMonstersFromDigState` to `MonsterService`

Both methods contain pure game-state logic:
- `SpawnKeysForLevel` — creates key `ItemInstance` objects, assigns to monsters or floor drops
- `RestoreMonstersFromDigState` — re-attaches `MonsterConfig` references and loads into service

Both require `ItemStorageService` access. `MonsterService` already holds
`_itemStorage` (optional). If null, these methods are no-ops — same as current
scene behavior.

**New APIs on `MonsterService`:**
```csharp
public void SpawnKeysForLevel(CelestialBodyState digState, SphereDungeonLayout layout,
    int depthLevel, IDefinitionStore defs)

public bool RestoreFromDigState(CelestialBodyState digState)
```

The scene call in `UpdateMonsters()` becomes:
```csharp
if (!_monsterService.RestoreFromDigState(digState))
{
    _monsterService.SpawnForLevel(layout.Rooms, layout.Corridors, depthLevel);
    _monsterService.SpawnKeysForLevel(digState, layout, depthLevel, _definitionStore!);
}
```

**Files changed:** `MonsterService.cs`, `DungeonGameScene.cs`  
**Risk:** Medium (ItemStorage threading + key item creation logic)

---

## Phase 2 — GFX Class Extractions (rendering separation)

These are pure rendering methods that belong in GraphicsEngine but should be
their own classes. They are blocked by shared dependencies, so a
`SceneRenderContext` parameter bag is introduced first.

### Phase 2A — Extract `SpaceRenderer`

**Methods to move (~200 lines):**
- `DrawSpaceView(sb, origin)`
- `DrawStarField(sb, origin)`
- `DrawSpacePlanets(sb, origin)`
- `DrawPlanetLabels(sb, origin)`
- `DrawDepartureTransition(sb)`
- `GetPlanetColor(name)` — static
- `HashStarPosition(x, y)` — static

**New file:** `RandomDungeonFighter.GraphicsEngine/Rendering/SpaceRenderer.cs`

Dependencies needed from scene: `_sessionController`, `_world`, `_tileSize`,
`_cameraPx`, `_font`, `_px` (pixel texture), `_floatingTextMgr`.

These are passed via constructor. Scene calls `_spaceRenderer.Draw(sb, origin)`.

**Files changed:** New `SpaceRenderer.cs`, `DungeonGameScene.cs`  
**Risk:** Medium (many shared state references)

---

### Phase 2B — Extract `DebugOverlayRenderer`

**Methods to move (~350 lines):**
- `DrawCollisionDebug(sb, origin)`
- `DrawLosDebug(sb, origin)`
- `DrawLayerDebugView(sb, origin, layerDepth)`
- `DrawTileDurability(sb, origin)`
- `DrawStructureInfoPanel(sb, map)`
- `DrawStructureHoverOutline(sb, origin, map)`
- `DrawTileLegend(sb)`
- `DrawTileCoordinates(sb, origin, map)`
- `DrawSegmentLabels(sb, origin)`

**New file:** `RandomDungeonFighter.GraphicsEngine/Rendering/DebugOverlayRenderer.cs`

**Files changed:** New `DebugOverlayRenderer.cs`, `DungeonGameScene.cs`  
**Risk:** Medium

---

### Phase 2C — Extract `DungeonHudManager`

**Methods to move (~400 lines):**
- `SetupHud()`
- `SetupDebugWindow(skin, tbStyle, checkBoxStyle)`
- `UpdateHudLabels()`
- `UpdateStaminaHud()`
- `UpdateLifeforceHud()`
- `UpdateEncumbranceHud()`
- `UpdateEssenceHud()`
- `UpdateWeaponConditionHud()`
- `RebuildWeaponPartBars(weapon)`

**New file:** `RandomDungeonFighter.GraphicsEngine/UI/DungeonHudManager.cs`

**Files changed:** New `DungeonHudManager.cs`, `DungeonGameScene.cs`  
**Risk:** Medium-high (HUD setup has tight coupling to Nez.UI scene stage)

---

## Phase 4 — Update() Dispatcher

After Phase 3 removes game logic from `Update()`, the remaining ~460-line
method collapses to a ~60-80 line dispatcher:

```csharp
public override void Update()
{
    var mouse = Mouse.GetState();
    var keyboard = Keyboard.GetState();

    HandleCameraPan(mouse);
    HandleDebugToggles(keyboard);
    HandleRightClick(mouse);
    HandleLeftClick(mouse, keyboard);

    var underground = _sessionController.IsUnderground;
    ProcessDigSwing(mouse, underground);

    RegenerateResources();          // calls _staminaService + character.RegenerateLifeforce
    UpdateMonsters(Time.DeltaTime);

    _floatingTextMgr.Update();
    _hudManager.UpdateHudLabels();  // after Phase 2C
}
```

**Files changed:** `DungeonGameScene.cs` only  
**Risk:** Low (mechanical split, no logic change)

---

## Phase 5 — Field Group Structs (cosmetic)

Group related fields into nested structs or separate field regions:

| Struct | Fields | Count |
|---|---|---|
| `DebugDisplaySettings` | All `_show*` / `_draw*` bool toggles | ~17 |
| `WeaponDisplayCache` | Weapon texture + condition display fields | ~8 |
| `SwingAnimationState` | `_digCooldown`, `_currentDigInterval`, swing active | ~5 |

**Files changed:** `DungeonGameScene.cs` only  
**Risk:** Very low

---

## Execution Order

```
Phase 3A   Wire regen to Core services            (quick win, ~15 min)
Phase 3B   PersistMonstersToDigState → Core       (easy, ~20 min)
Phase 3C   ComputeMonsterAttackDamage → Core      (easy, ~15 min)
Phase 3D   Split TryPlayerAttack* methods         (medium, ~30 min)
Phase 3E   SpawnKeysForLevel + RestoreFrom → Core (medium, ~45 min)
Phase 2A   SpaceRenderer extraction               (medium, ~45 min)
Phase 2B   DebugOverlayRenderer extraction        (medium, ~60 min)
Phase 2C   DungeonHudManager extraction           (medium-high, ~60 min)
Phase 4    Update() dispatcher thinning           (low risk, ~20 min)
Phase 5    Field group structs                    (cosmetic, ~20 min)
```

**Build check:** After every single phase before proceeding.

---

## Progress Tracker

| Phase | Status | Notes |
|---|---|---|
| 3A — Wire regen to Core | ✅ Done | `RegenerateStamina` deleted, calls Core directly |
| 3B — PersistMonsters → Core | ✅ Done | `MonsterService.PersistToDigState()` added |
| 3C — ComputeAttackDamage → Core | ✅ Done | `MonsterService.ComputeAttackDamage()` added |
| 3D — Split TryPlayerAttack* | ✅ Done | Methods trimmed, presentation-only scene code kept |
| 3E — SpawnKeys + Restore → Core | ✅ Done | `MonsterService.SpawnKeysForLevel()` + `RestoreFromDigState()` added |
| 2A — SpaceRenderer | ✅ Done | `SpaceRenderer.cs` extracted, wired via `_spaceRenderer` |
| 2B — DebugOverlayRenderer | ✅ Done | `DebugOverlayRenderer.cs` extracted, wired via `_debugOverlay` |
| 2C — DungeonHudManager | ⏭ Skipped | HUD too tightly coupled to Nez.UI scene stage; deferred |
| 4 — Update() dispatcher | ✅ Done | 6 helpers extracted; Update() ~80 lines |
| 5 — Field group structs | ✅ Done | Region headers added for render toggles + debug overlay flags |
