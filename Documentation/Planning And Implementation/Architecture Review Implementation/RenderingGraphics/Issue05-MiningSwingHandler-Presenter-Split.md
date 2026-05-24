# Issue 05 — MiningSwingHandler Presenter Split

**Severity:** High  
**Refactor stage:** 2 (phase 1) → 3 (phase 2)  
**Depends on:** Issue 02, Issue 07 (drops), Issue 20 (arch tests)  
**Related:** [MiningSwingSystemAnalysis](../../Architecture/MiningSwingAnalysis/MiningSwingSystemAnalysis.md), [MiningSwingObbTrigger](../../Planning%20And%20Implementation/MiningSwingObbTrigger/MiningSwingObbTrigger.md), Issue 06

---

## 1. Deep dive — current architecture

### Class role

`MiningSwingHandler` (~1,636 lines, Graphics) — documented as handling:

- Weapon resolution, swing execution, ore resistance, material deposit
- Dropped-part spawning, floating-text feedback

Namespace: `RandomDungeonFighter.GraphicsEngine.Scenes` (scene-adjacent handler).

### Core services already available

| Core type | Role |
|-----------|------|
| `IMiningSwingOrchestrator` / `MiningSwingOrchestrator` | Full swing execution (Items facade) |
| `MiningDamageService` | Damage to creatures/objects when mining hits entities |
| `MiningYieldService` | Yield volumes, deterministic material hashing |
| `GameSessionController.TryDigVoxelAt` | Authoritative voxel HP / break |
| `GripAssessmentService` | Whether grip supports swing |

Handler **already references** `_combatOrchestrator` but still implements dig timing, ray traces, cooldowns, and maintains local `List<DroppedPart>`.

### Frame integration

[DungeonGameScene.Update.cs](../../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs):

- `_interaction.TickMiningCooldown()` before session update
- `_combatController.TickUndergroundMiningSwing(dt)` after session update when not popup blocked

Mouse routing: `DungeonInteractionController` → handler methods on click/hold.

### Duplication signal

Specification folder `MiningSwingAnalysis` documents intended flow: Graphics should call `IMiningSwingOrchestrator.ExecuteSwing`, but handler still encodes dig interval, wall-stop, and `MineVoxelResult` handling inline.

---

## 2. Problem analysis

**Why it matters**

- Game rules cannot run without Nez/XNA/time/mouse.
- Save/continue must reconcile Graphics `DroppedPart` with Core `WorldDropService` / placed objects.
- Issue 06 melee timing intertwined via shared swing selection in `DungeonMeleeCombatController`.

**Future failure modes**

- Two dig code paths after Core API changes
- Headless balance tests impossible

---

## 3. Target design

### Core command API

```csharp
public sealed class MiningSwingCommand
{
    public required PlayerSwingKind SwingKind { get; init; }
    public required int TargetTileX { get; init; }
    public required int TargetTileY { get; init; }
    public required PlayerWeaponPose Pose { get; init; }
}

public sealed class MiningSwingResult
{
    public IReadOnlyList<MineVoxelResult> DigResults { get; init; }
    public IReadOnlyList<WorldDropSpawned> DropsSpawned { get; init; }
    public bool BlockedByCooldown { get; init; }
    public bool BlockedByWall { get; init; }
}

public interface IMiningSessionService
{
    MiningSwingResult TryExecuteSwing(MiningSwingCommand command, float deltaSeconds);
    float DigCooldownRemaining { get; }
}
```

Implement in Core using existing orchestrator + `GameSessionController` dig APIs. Cooldowns and ore resistance live here.

### Graphics presenter

Rename/split to `MiningSwingPresenter` (~400–600 lines max):

- Subscribes to mouse via `DungeonInteractionController`
- Builds `MiningSwingCommand` from scene state
- Calls `IMiningSessionService`
- Plays VFX: floating text, ray debug overlays, sound, limb clip freeze (`MiningSwingWallStop`)

### Delete from Graphics

- Direct `TryDigVoxelAt` calls (enforced by Issue 20)
- Local authoritative drop list — use Core drop IDs for render (Issue 07)

---

## 4. Implementation plan

### Phase 1 — Core service wrapper (no Graphics delete yet)

1. Add `IMiningSessionService` + implementation delegating to orchestrator + GSC.
2. Move `DigCooldown`, `CurrentDigInterval`, ore resistance checks from handler into service.
3. Handler calls service; compare behavior with characterization test using recorded inputs.

### Phase 2 — Drop spawn authority

1. Service returns `WorldDropSpawned` entity ids; presenter registers visuals via `DungeonDropRuntime` read-only sync (Issue 07).

### Phase 3 — Slim presenter

1. Delete duplicated logic from handler; keep debug draw lists.
2. Update [MiningSwingHandlerTest](../../../../RandomDungeonFighter.GraphicsEngine.Tests/Services/Handlers/MiningSwingHandlerTest.cs) to mock `IMiningSessionService`.

### Files to create (Core)

- `Services/Mining/IMiningSessionService.cs`
- `Services/Mining/MiningSessionService.cs`
- `Services/Mining/MiningSwingCommand.cs`, `MiningSwingResult.cs`

### Files to modify

- `MiningSwingHandler.cs` → presenter
- `DungeonGameScene.Bootstrap.cs` — wire service
- `DungeonInteractionController.cs` — route to presenter interface

---

## 5. Testing strategy

- Core unit: cooldown, resistance, dig result aggregation with fake GSC
- Graphics: `MiningSwingWallStopTest` still passes (presentation)
- Integration: mine voxel → inventory/material stack unchanged end-to-end

---

## 6. Acceptance criteria

- [ ] Zero `TryDigVoxelAt` in Graphics (except allowlisted test doubles per Issue 20).
- [ ] `MiningSwingHandler` (or presenter) &lt; 700 lines.
- [ ] Headless test executes one swing via `IMiningSessionService` only.

---

## 7. Risks

**Change size:** Large | **Risk:** High — player feel (cooldown, wall stop)
