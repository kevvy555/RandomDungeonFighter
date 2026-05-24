# Issue 01 — GameSessionController Decomposition

**Severity:** High  
**Refactor stage:** 3  
**Depends on:** Issue 03 (RNG), Issue 19 (characterization tests), Issue 02 (pose provider) recommended first  
**Related:** Issue 14, Issue 17 (G1), [Weapon OBB analysis](../../Analysis/WeaponObbTileCollision/weapon-obb-tile-collision.md)

---

## 1. Deep dive — current architecture

### Ownership

`GameSessionController` (~3,968 lines) is the per-frame **player–world locomotion and mining authority** for an active dungeon run. It is **not** the combat orchestrator (`CombatService`, `CreatureMeleeCombatService`) or save orchestrator (`GameSaveService`).

### Entry point

```547:547:RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs
    public void Update(InputState input, float deltaSeconds)
```

`Update` branches on mode flags set during play:

| Mode | Private flags | Responsibilities (representative) |
|------|---------------|-----------------------------------|
| Space | `_spaceMode`, `_spaceX/Y/Z`, velocities | Free flight, gravity, re-entry grace, nearest-sphere snap |
| Surface | `_surfaceMode`, `_sphereTheta/Phi`, altitude | Rolling-ball movement on celestial body, jump, sprint, stamina drain |
| Underground | `_undergroundMode`, `_zSliceZ` | Cross-section view, tile movement, stairs, dig depth |
| Shared | — | Facing, `CharacterMovement.Step`, door push/swing via `CelestialBodyState.Doors`, segment boundary transitions via `SpatialManager`, weapon OBB clearance |

### State held on the controller (not on `GameSession`)

Dozens of fields mirror `ControllerSnapshot` plus runtime-only overlays (`_surfaceTileTypes`, `_surfaceDugOverlay`, dig-entry indices). `ControllerSnapshot` already lists the intended persisted subset — see [ControllerSnapshot.cs](../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/ControllerSnapshot.cs).

### External dependencies per frame

- `GameSession` — `SegmentWorld`, `SpatialManager`, dig states, scenarios
- `MultiplayerManager.UpdateLocalPlayer` — position sync
- `CharacterService` / `IStaminaService` — strength, stamina zones
- `InjuryEffectService` — movement penalties
- Graphics-injected: `PlayerWeaponGetter`, `WeaponCollisionDefs`, `PlayerHandTileOffset`, foreshortening scales

### Mining / voxel API surface (called from Graphics)

Public methods include `TryDigVoxelAt`, `GetVoxelHpFraction`, `ApplyVoxelErosionMask`, Z-slice changes, underground enter/exit. These mutate `VoxelDigState` on the active celestial body.

### Why size is not justified

A coordinator may be large, but this type **implements** algorithms (surface projection, space physics constants, segment travel edge cases) rather than delegating to focused services. Changes to one mode risk regressions in others because control flow is interleaved in one `Update` method family.

---

## 2. Problem analysis

**Why it matters**

- Refactors to movement, mining, or save/load require editing a single high-churn file.
- Unit tests cannot target surface vs underground vs space in isolation.
- Headless simulation and multiplayer authority need a smaller, stable tick API.

**Future failure modes**

- New traversal mode (e.g. vehicle, cutscene rail) copy-pastes another branch into `Update`.
- Save/continue bugs when controller fields are added but not added to `ControllerSnapshot` / serializer (see G1).
- Engine port blocked: too much “how the world moves” mixed with session wiring.

---

## 3. Target design

### Thin coordinator

```text
GameSessionController
  - owns active ISessionTraversalMode
  - owns IVoxelMiningService, ISegmentTravelService, IDoorInteractionService (injected)
  - Update(InputState, dt) => mode.Update(...) then shared services
  - CaptureSnapshot() / RestoreSnapshot(ControllerSnapshot)
```

### Mode strategy interface (Core, engine-agnostic)

```csharp
internal interface ISessionTraversalMode
{
    SessionTraversalKind Kind { get; }
    void Update(GameSessionTraversalContext ctx, InputState input, float deltaSeconds);
    void OnEnter(GameSessionTraversalContext ctx);
    void OnExit(GameSessionTraversalContext ctx);
    void AppendSnapshot(ControllerSnapshot.Builder builder);
}
```

Implementations: `SurfaceTraversalMode`, `UndergroundTraversalMode`, `SpaceTraversalMode`.

`GameSessionTraversalContext` is a **struct or readonly record** holding references to `GameSession`, `SegmentWorld`, `SpatialManager`, stamina/injury services — **no Graphics types**.

### Extracted services (shared across modes)

| Service | Extract from GSC |
|---------|------------------|
| `IVoxelMiningService` | `TryDigVoxelAt`, HP, erosion mask, chunk emission constants |
| `ISegmentTravelService` | Boundary crossing, neighbor map load triggers |
| `IDoorInteractionService` | Push/swing coordination with `DoorManager` / dig state |
| `IWeaponObbCollisionService` | OBB build + `World.IsWeaponObbsClear` (uses Issue 02 pose provider) |

### Line-count targets

- `GameSessionController`: **&lt; 800** lines (dispatch + wiring only)
- Each mode class: **&lt; 400** lines
- Each extracted service: **&lt; 300** lines where possible

---

## 4. Implementation plan

### Phase 0 — Safety net (required before code moves)

1. Add `GameSessionControllerCharacterizationTest` in `CoreGameEngine.IntegrationTests` or `CoreGameEngine.Tests`:
   - Surface: move N frames with fixed `InputState`, assert player segment/tile bounds.
   - Underground: enter dig, change Z-slice, assert map layer.
   - Space: trigger escape velocity entry (if test harness supports), assert `_spaceMode` via public `IsSpaceMode`.
2. Snapshot round-trip test: `CaptureSnapshot` → new controller → `RestoreSnapshot` → assert flags (may need to expose package-internal helpers).

### Phase 1 — Extract services without changing behavior

1. Create folder `Gameplay/Session/Traversal/`.
2. Move voxel methods to `VoxelMiningService` implementing `IVoxelMiningService`; GSC delegates one-liners.
3. Move segment transition block to `SegmentTravelService`.
4. Move door push block to `DoorInteractionService`.
5. Run full test suite.

### Phase 2 — Introduce mode classes

1. Implement `SurfaceTraversalMode` — move all `_surface*` logic and `ApplySurfaceProjection` helpers.
2. Implement `UndergroundTraversalMode` — Z-slice, underground movement branch.
3. Implement `SpaceTraversalMode` — space velocity integration.
4. GSC `Update` becomes: `ActiveMode.Update(ctx, input, dt)` + shared weapon OBB + multiplayer sync.
5. Mode transitions (`EnterUnderground`, `ExitToSurface`, `EnterSpace`) call `OnExit`/`OnEnter` on modes.

### Phase 3 — Wire snapshot and persistence

1. Each mode implements `AppendSnapshot` / static `Restore` factory.
2. Align with [G1](../Persistence%20Save%20Continue%20Consistency%20Audit/PersistanceFixes/G1-TraversalModeAndControllerSnapshot.md) DTO (Issue 17).

### Files to create

- `Gameplay/Session/Traversal/ISessionTraversalMode.cs`
- `Gameplay/Session/Traversal/GameSessionTraversalContext.cs`
- `Gameplay/Session/Traversal/SurfaceTraversalMode.cs`
- `Gameplay/Session/Traversal/UndergroundTraversalMode.cs`
- `Gameplay/Session/Traversal/SpaceTraversalMode.cs`
- `Gameplay/Session/Services/IVoxelMiningService.cs`, `VoxelMiningService.cs`
- `Gameplay/Session/Services/ISegmentTravelService.cs`, `SegmentTravelService.cs`
- `Gameplay/Session/Services/IDoorInteractionService.cs`, `DoorInteractionService.cs`

### Files to modify

- `GameSessionController.cs` — shrink to coordinator
- `DungeonGameScene.Update.cs` — no API change if public surface preserved
- Tests under `Gameplay/Session/` mirroring folder structure

### Files not to change in this issue

- `CombatService`, `MonsterService` (except Issue 14 tick move)
- Graphics handlers (Issues 5–6)

---

## 5. Testing strategy

| Layer | Tests |
|-------|--------|
| Unit | Each mode with mocked `GameSessionTraversalContext` (minimal world stub) |
| Unit | `VoxelMiningService` dig HP progression |
| Integration | Existing dungeon/movement integration tests must pass unchanged |
| Manual | Surface walk, underground mine, space exit/re-entry, segment boundary |

---

## 6. Acceptance criteria

- [ ] `GameSessionController.cs` ≤ 800 lines OR modes each ≤ 400 lines with documented exceptions in README.
- [ ] No new public Graphics dependencies in Core.
- [ ] Characterization tests from Phase 0 pass before and after.
- [ ] `ControllerSnapshot` capture/restore covers all mode flags used in `Update` branches.
- [ ] Continue restores traversal mode when G1 DTO present.

---

## 7. Risks and rollback

| Risk | Mitigation |
|------|------------|
| Subtle movement regressions | Phase 0 golden tests; compare player tile traces |
| Branch-cut / spherical math bugs | Keep unwrapped phi/theta moves verbatim in first extraction |
| Partial refactor leaves dual paths | Feature flag `UseTraversalModes` only if needed; prefer single path |

**Rollback:** Revert mode extraction commits; keep Phase 0 tests to detect drift.

**Change size:** Large  
**Risk:** High
