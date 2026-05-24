# Issue 10 — Gameplay Input Mask Policy

**Severity:** Medium  
**Refactor stage:** 1  
**Depends on:** None  
**Related:** Issue 14 (monster tick gating), Issue 09

---

## 1. Deep dive — current architecture

### HUD gating in scene update

```51:76:RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs
        var popupOpen = _hud.IsBlockingGameplayUiOpen;
        ...
        var input = BuildInputState(popupOpen, blockMoveForAttackMotion: _attack.AttackRunner is not null);
```

When `popupOpen`:

- Hover tile cleared
- Mining cooldown tick may still run on interaction controller (partial)
- `_combatController.TickUndergroundMiningSwing` skipped
- `_monsters.Update` skipped (underground)
- Movement zeroed via `InputState` builder

### Sources of “blocked input”

| Source | Effect |
|--------|--------|
| Inventory / modals | `popupOpen` |
| Attack motion | `blockMoveForAttackMotion` |
| Arena overlay | early `return` at top of `Update` |
| Compact combat panel | blocks scroll zoom only |

All implemented in Graphics — Core sees only zeroed `InputState`.

---

## 2. Problem analysis

**Why it matters**

- Multiplayer pause, cutscenes, and admin tools need explicit **reason codes**, not implicit UI state.
- Monster simulation paused in Graphics but player `GameSessionController.Update` still runs — inconsistent freeze semantics.

**Future failure modes**

- “Paused” game still drains stamina because Core tick runs
- Desync between UI modal and AI tick

---

## 3. Target design

### Core flags

```csharp
[Flags]
public enum GameplayInputMask
{
    None = 0,
    BlockMovement = 1 << 0,
    BlockMining = 1 << 1,
    BlockCombat = 1 << 2,
    BlockMonsterSim = 1 << 3,
    BlockCamera = 1 << 4,
}

public sealed class GameplayInputPolicy
{
    public GameplayInputMask Mask { get; init; }
    public static GameplayInputPolicy FromHud(bool modalOpen, bool attackInProgress) => ...;
}
```

### Application

- `BuildInputState` in Graphics sets `InputState` from policy.
- `GameSessionController` receives policy or reads `Session.InputPolicy` updated each frame **before** tick.
- Issue 14: `BlockMonsterSim` respected in Core monster tick, not Graphics `if`.

---

## 4. Implementation plan

1. Add `GameplayInputMask` + `GameplayInputPolicy` in Core `Gameplay/Player/`.
2. Extend `InputState` or parallel `SessionTickContext` with mask.
3. Refactor `DungeonGameScene.BuildInputState` to compute policy from HUD + attack state.
4. Move monster skip from Graphics to Core (coordinate with Issue 14).
5. Document mask combinations in XML doc on enum.

### Tests

- Unit: modal open → movement blocked, policy flags set
- Unit: attack in progress → `BlockMovement` only

---

## 5. Acceptance criteria

- [ ] All gameplay block reasons represented in Core-visible mask.
- [ ] No hidden “skip monster update” only in Graphics when policy says sim frozen.
- [ ] Arena overlay sets explicit mask or pauses session tick.

---

## 6. Risks

**Change size:** Small–Medium | **Risk:** Low
