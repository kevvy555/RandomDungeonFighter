# Issue 08 — Renderer Read-Only Guardrails

**Severity:** Low  
**Refactor stage:** 1  
**Depends on:** Issue 02 (pose provider) for full compliance  
**Related:** [RenderingSystemDeepDive](../../Planning%20And%20Implementation/Analysis/RenderingSystemDeepDive/Traceability.md)

---

## 1. Deep dive — current architecture

### Appropriate size

Large renderers are expected for 2.5D dungeon view:

- `DungeonTileRenderer` (~1,343 lines) — tiles, layers, foreshortening
- `CreatureLimbRenderer` (~809 lines) — limbs + **motion coupling**
- `DungeonRenderCoordinator` (~775 lines) — orchestrates draw order, reads `_sessionController.World`

### Risk: logic creep

`CreatureLimbRenderer` participates in movement feel (`StrideSpeedMultiplier` fed back to GSC). Grip/world tile math duplicated with session (Issue 02).

`DungeonRenderCoordinator` correctly documents reading live world after segment swaps.

---

## 2. Problem analysis

**Why it matters**

- Renderers are tempting places for “just one more” collision fix.
- Violates target: simulation state mutations only in Core tick.

**Future failure modes**

- Untestable draw-path side effects
- Frame-order bugs (draw then sim vs sim then draw)

---

## 3. Target design

### Policy (document + enforce)

1. Renderers **must not** call `GameSessionController.TryDig*`, `CharacterService` mutators, or `CombatService.ResolveCombat`.
2. Renderers **may** read: world tiles, creature snapshots, pose DTOs, debug overlays.
3. Motion outputs that affect simulation go through `IPlayerWeaponPoseProvider` / published stride multipliers via explicit **simulation-facing** interface, not ad hoc public fields on renderers.

### Code guard

Add comment block + analyzer test (Issue 20) listing allowed Core read types from `Services/Rendering/**`.

Optional: `IRenderSnapshot` built once per frame in `DungeonRenderCoordinator.BuildSnapshot()` — renderers receive snapshot only.

---

## 4. Implementation plan

1. Add `Rendering/ARCHITECTURE.md` in Graphics with rules (or section in copilot-instructions).
2. Audit `CreatureLimbRenderer` for mutations; move any world changes to Core.
3. Add `DungeonRenderCoordinator.BuildRenderSnapshot()` stub; migrate `FloorDropRenderer` first.
4. Route `StrideSpeedMultiplier` through `IPlayerLocomotionPresentation` interface implemented by renderer, consumed by GSC (explicit contract).

### Files to modify

- `DungeonRenderCoordinator.cs`
- `CreatureLimbRenderer.cs`
- `DungeonGameScene.Update.cs` (snapshot build call before draw)

---

## 5. Acceptance criteria

- [ ] No renderer file contains `TryDig` or `ResolveCombat`.
- [ ] `BuildRenderSnapshot` used by at least floor drops + tiles.
- [ ] Stride multiplier documented as presentation→sim feedback channel.

---

## 6. Risks

**Change size:** Small | **Risk:** Low
