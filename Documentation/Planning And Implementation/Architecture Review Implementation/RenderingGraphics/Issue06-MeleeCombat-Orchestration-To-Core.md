# Issue 06 — Melee Combat Orchestration To Core

**Severity:** High  
**Refactor stage:** 3  
**Depends on:** Issue 03, Issue 14, Issue 02  
**Related:** [MeleeCombatPipelineTrace](../../Planning%20And%20Implementation/MeleeCombatPipelineTrace/MeleeCombatPipelineTrace.md), [CombatArchitectureFindings](../../Planning%20And%20Implementation/CombatSystemDeepDive/CombatArchitectureFindings.md), Issue 05

---

## 1. Deep dive — current architecture

### Resolution layer (correct — keep)

- `CreatureMeleeCombatService.ResolvePlayerVsNearestMonster` / `ResolveMonsterVsPlayer`
- Both call `CombatService.ResolveCombat` / batch APIs
- Hitboxes built in Core (`BuildWeaponHitboxes`, `BuildCreatureBodyHitbox`)

### Orchestration layer (split — problem)

`DungeonMeleeCombatController` (~780 lines, Graphics):

- Owns doc: “all melee combat logic”
- `PlayerMeleeBaseRecoverySeconds = 0.35f`
- `ProcessPlayerAttackMotion`, `TickCombatServices`, mining-vs-combat swing selection
- Wires `AttackMotionRunner`, `DungeonPlayerAttackState`, `DungeonCombatPipeline`
- Coordinates monster melee runners via `DungeonMonsterController`

### Player vs monster tick asymmetry

| Actor | Who ticks motion / attack state |
|-------|--------------------------------|
| Player | Graphics `DungeonMeleeCombatController` after `GameSessionController.Update` |
| Monster | Graphics `_monsters.Update` when underground (Issue 14) + AI in Core |

### Debug bypass

`DungeonHudController` can call `CombatService.ResolveCombat` directly for debug strikes — bypasses motion and range checks.

---

## 2. Problem analysis

**Why it matters**

- **Resolution parity** exists; **orchestration parity** does not.
- Replay/network need single tick entry for “who may attack this frame.”
- Mining/combat swing selection split across handler and melee controller.

**Future failure modes**

- New attack type implemented only in Graphics → monsters and players diverge
- HUD debug path becomes de facto gameplay API

---

## 3. Target design

### Core attack tick

```csharp
public interface IPlayerAttackController
{
    void Tick(float deltaSeconds, InputState input, PlayerWeaponPose pose);
    bool IsAttackInProgress { get; }
    bool BlocksMovement { get; }
}

public interface IMonsterAttackScheduler
{
    void Tick(float deltaSeconds, UndergroundCombatContext ctx);
}
```

Implementations live in Core `Combat/Motion/` near `AttackMotionRunner`.

`GameSessionController.Update` or `GameSession.Tick` invokes:

1. `IPlayerAttackController.Tick`
2. `IMonsterAttackScheduler.Tick` (when underground) — aligns with Issue 14

### Graphics role

`DungeonMeleeCombatPresenter`:

- Reads attack events (`AttackStarted`, `HitResolved`, `RecoveryEnded`)
- Updates limb clips, floating text, sound via `DungeonCombatPresentationController`
- **No** `ResolveCombat` calls except debug behind `#if DEBUG` or dedicated `CombatDebugService` in Core

### Constants

Move `PlayerMeleeBaseRecoverySeconds` to Core `Combat/Motion/PlayerMeleeTiming.cs` (data-driven later via definitions).

---

## 4. Implementation plan

1. Map all `DungeonMeleeCombatController` public methods to “rule” vs “presentation” columns.
2. Extract rule methods to `PlayerAttackController` in Core; inject `CreatureMeleeCombatService`, `CharacterService`.
3. Move recovery timers and swing gating into Core controller.
4. Graphics presenter subscribes to `CombatService.CombatResolved` (already exists) for VFX.
5. Remove direct `ResolveCombat` from `DungeonHudController`; replace with `ICombatDebugService` in Core (no-op in release).
6. Unify mining vs combat swing selection in Core `SwingKindSelector` used by both Issue 05 and 06.

### Files to create

- `Combat/Motion/PlayerAttackController.cs`
- `Combat/Motion/IMonsterAttackScheduler.cs` (or extend `MonsterService`)

### Files to modify

- `DungeonMeleeCombatController.cs` — shrink to presenter
- `DungeonGameScene.Update.cs` — call session tick only
- `DungeonHudController.cs` — debug path

---

## 5. Acceptance criteria

- [ ] Player and monster attacks scheduled from Core tick.
- [ ] Graphics has no `ResolveCombat` in production code paths.
- [ ] Existing melee integration tests / manual combat scenarios unchanged.

---

## 6. Risks

**Change size:** Large | **Risk:** High — combat feel and animation sync
