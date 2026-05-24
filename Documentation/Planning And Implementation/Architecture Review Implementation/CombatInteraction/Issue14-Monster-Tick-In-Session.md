# Issue 14 — Monster Tick In Session

**Severity:** Medium  
**Refactor stage:** 2  
**Depends on:** Issue 10 (input mask for freeze)  
**Related:** Issue 06, [MonsterService.cs](../../../../RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs)

---

## 1. Deep dive — current architecture

### Graphics-owned tick

```109:113:RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs
        if (_sessionController.IsUndergroundMode && _monsterService is not null)
        {
            UpdateMonsterHandTileOffsets();
            _monsters.Update(Time.DeltaTime);
        }
```

`DungeonMonsterController.Update` forwards to `MonsterService` + AI.

### Player tick

`_sessionController.Update(input, dt)` runs **unconditionally** (subject to input zeroing when modal open).

### Core structure

- `MonsterService` (~1,292 lines) — spawn, lists, combat hooks, corpse handling
- `MonsterAI` (~1,075 lines) — per-monster behavior

AI expects underground context but is invoked from Graphics layer.

---

## 2. Problem analysis

**Why it matters**

- Headless sim forgets monster tick if host does not replicate Graphics branch.
- Pause semantics inconsistent (Issue 10): player world may update while monsters frozen by UI.
- Future authoritative server must tick monsters with session, not with client renderer.

**Future failure modes**

- Multiplayer clients desync monster positions
- Continue loads monsters but AI paused until underground flag toggles

---

## 3. Target design

### Core session tick

```csharp
// GameSessionController.Update tail, or GameSession.Tick:
if (IsUndergroundMode && !_inputPolicy.Mask.HasFlag(BlockMonsterSim))
    _monsterService.Tick(deltaSeconds, MonsterTickContext.From(this));
```

### Graphics

- `DungeonMonsterController` becomes render-only: sync sprites from `MonsterService` public read model.
- `UpdateMonsterHandTileOffsets` remains Graphics → pose snapshot (Issue 02) applied **before** Core tick.

### Optional split (later)

- `IMonsterBrain` from `MonsterAI`
- `MonsterSimulationService` owns tick; `MonsterService` becomes facade

Not required for this issue — move tick only first.

---

## 4. Implementation plan

1. Add `MonsterService.Tick(float dt, MonsterTickContext ctx)` if not public; consolidate logic currently called from `DungeonMonsterController`.
2. Call from `GameSessionController.Update` when underground.
3. Remove Graphics `_monsters.Update` call; keep presentation update for animations if separate.
4. Wire `GameplayInputMask.BlockMonsterSim` (Issue 10).
5. Integration test: underground session ticks monster position without Graphics scene.

### Files to modify

- `GameSessionController.cs`
- `DungeonGameScene.Update.cs`
- `DungeonMonsterController.cs`
- `MonsterService.cs` (expose tick entry)

---

## 5. Acceptance criteria

- [ ] Monster AI advances in headless test with underground session.
- [ ] Modal open freezes monsters via Core mask, not Graphics `if`.
- [ ] Surface mode does not tick monsters (unchanged behavior).

---

## 6. Risks

**Change size:** Medium | **Risk:** Medium — timing vs frame rate, hand offsets order
