# Limb Inspector — Implementation Plan

Trackable plan for repurposing the left debug panel and keyboard controls: **type-level** selection, **player-only** pose tweaks, **type-level** visibility, and gated input.

**Status legend:** use `[ ]` / `[x]` in your copy as you complete work, or maintain a short **Progress log** at the bottom.

---

## Goals (v1)

- Single **selected** `BodyPartType` at a time (checkboxes, radio-style exclusivity).
- **Arrows** (game screen, gated): Up/Down = pitch, Left/Right = rotation — applied to **all instances** of that type (e.g. both upper arms, all fingers).
- **PageUp**: toggle **visibility** (hide/show) for the **selected** type only; **no-op** if nothing selected.
- **Insert**: reset debug rotation/pitch offsets for **selected** type only; **no-op** if nothing selected.
- **Backspace**: reset **all** debug offsets (global clear), regardless of selection.
- **Organs**: row for visibility + selection only; **no** rotation/pitch from arrows when an organ type is selected.
- **Player only** — no monster/corpse wiring in v1.
- **WASD** remains movement; arrows **not** used for locomotion.
- **Menu / modal UI**: when UI owns keyboard, arrows (and PageUp if UI uses it) serve **UI**, not the limb inspector.
- Rename **`DebugTransparencyPanel`** → **`LimbInspectorPanel`** (or agreed name).

---

## Non-goals (v1)

- Per-side or per-digit selection in the UI (inspector intentionally batches for fewer checkboxes).
- Limb inspector driving **MonsterRenderer** / `DrawWithPose` for non-player entities.
- Remapping Home/End/PageDown for movement (not required).

---

## Dependencies & references

| Area | Files / types (indicative) |
|------|----------------------------|
| Input | `InputAction.cs`, `DungeonKeyMap.cs`, `NezInputActionSource.cs` |
| Scene | `DungeonGameScene.cs` (debug keys, panel, `HiddenPartTypes` wiring) |
| Player draw | `DungeonTileRenderer.cs` (`HiddenPartTypes`, `_limbRenderer.Draw`) |
| Pose apply | `CreatureLimbRenderer.cs` (`ApplyDebugArmOffsets` → generalised apply) |
| UI | `DebugTransparencyPanel.cs` → rename + new behaviour |
| Pose model | `AnimationPose`, `PartPose` in CoreGameEngine |

---

## Phase 0 — Spec lock-in (this document)

- [ ] Stakeholders agree: gates, keys, no-selection behaviour, player-only scope.
- [ ] File name / path for this plan is the source of truth for v1 behaviour.

---

## Phase 1 — Input actions & bindings

- [ ] Add or rename `InputAction` entries for: pitch up/down, rotation left/right, visibility toggle, reset selected, reset all (names TBD in code, behaviour fixed here).
- [ ] `DungeonKeyMap`: bind **Up/Down/Left/Right** to limb pitch/rotation actions.
- [ ] Bind **PageUp** to visibility toggle for selected type.
- [ ] Bind **Insert** = reset selected offsets; **Backspace** = reset all offsets.
- [ ] Remove obsolete **DebugArm*** bindings (Home/End/PageUp/PageDown arm debug) from default map if nothing else uses them.
- [ ] `NezInputActionSource`: map new `GameKey` usage if any new enum values are added.
- [ ] **Verify** no accidental overlap with `MoveUp` etc. on arrows — remove `GameKey.Up` from `MoveUp`/`MoveDown`/`TurnLeft`/`TurnRight` if they still list arrows (so arrows are exclusive to limb inspector on game screen). *Adjust only if current map still binds arrows to movement.*

---

## Phase 2 — Scene routing & gates (`DungeonGameScene`)

- [ ] Introduce or reuse a single place that answers: **creature debug mode on**, **no menu/modal consuming keyboard** (inventory closed, etc.).
- [ ] When **gated off**: do not process limb inspector keys (or let UI consume first).
- [ ] When **gated on** and **no selection**: arrow keys and PageUp **no-op**; Insert **no-op**; Backspace still clears **all** debug offsets (confirm product choice — default here: Backspace always clears all).
- [ ] When **gated on** and **limb (non-organ) selected**: handle arrows → update offset bag; PageUp → toggle type in hidden set.
- [ ] When **gated on** and **organ selected**: arrows **no-op**; PageUp toggles visibility for that organ type.
- [ ] Pass **hidden set** reference into `DungeonTileRenderer` / player limb path (same pattern as today with `_debugTransparencyPanel?.HiddenTypes`).
- [ ] Hold **inspector state** (selected type, hidden set, per-key offset dictionary) on scene or small dedicated type referenced by scene + panel.

---

## Phase 3 — Offset storage & apply (`CreatureLimbRenderer`)

- [ ] Replace `_debugArmRotation` / `_debugArmPitch` with a structure keyed by **`(BodyPartType, int sideIndex)`** (and document expansion from type-level selection in scene).
- [ ] Replace `ApplyDebugArmOffsets` with e.g. `ApplyLimbInspectorOffsets(AnimationPose pose, IReadOnlyDictionary<…> offsets)` (signature TBD) that merges rotation/pitch into matching pose entries for **all** matching keys.
- [ ] **Insert**: scene clears all dictionary entries whose `BodyPartType` matches selection; renderer reads updated dict.
- [ ] **Backspace**: scene clears entire dictionary.
- [ ] Ensure pose is **mutable copy** or same pattern as current `GetCurrentPose` + mutate before draw — no regression vs animation resolver.

---

## Phase 4 — UI (`LimbInspectorPanel`)

- [ ] Rename class/file from `DebugTransparencyPanel` to `LimbInspectorPanel` (update all references, e.g. `DungeonGameScene`).
- [ ] **Default**: all types **visible** (empty hidden set); **no** row selected on first open (arrows/PageUp/Insert no-op until user selects).
- [ ] Checkboxes: **exclusive selection** (only one checked); clicking sets `selectedType`, unchecks others.
- [ ] Row list: external parts + **Shoulder** if applicable + **organs** (visibility-only semantics in scene for organ selection + arrows).
- [ ] Optional: per-row **visible** indicator (if not duplicating PageUp-only workflow); label text **not** “checked = hidden” without explanation.
- [ ] `UpdateVisibility(isCreatureDebugMode)` unchanged in spirit: panel visible only in creature debug mode.
- [ ] Panel title / header copy updated (e.g. “Limb inspector”).

---

## Phase 5 — Wiring & cleanup

- [ ] `DungeonGameScene` construction / `SetupDebugWindow`: wire new panel type, connect selection + hidden set to scene handlers.
- [ ] `DungeonTileRenderer` / `_monsterRenderer`: `HiddenPartTypes` still sourced from inspector hidden set (monsters use same hide set if desired today — **v1 player limb offsets still player-only**; hidden set may still be global for visuals — document actual behaviour in code comments).
- [ ] Remove dead code paths for old arm-only debug if fully superseded.
- [ ] Manual test pass (see checklist below).

---

## Phase 6 — QA checklist (manual)

- [ ] Creature debug **off**: panel hidden; keys no-op (or unchanged non-limb behaviour).
- [ ] Creature debug **on**, **no selection**: arrows/PageUp/Insert no-op; Backspace clears all offsets.
- [ ] Select **UpperArm**: both arms move together; visibility PageUp hides/shows both.
- [ ] Select **Finger** / **Toe**: all instances move / hide together.
- [ ] Select **organ**: PageUp toggles visibility; arrows do not change pose.
- [ ] **Inventory** (or any arrow-using UI) **open**: arrows navigate UI; limb inspector does not steal input.
- [ ] **Insert** / **Backspace** behave as specified after edits.

---

## Risks & follow-ups (post-v1)

- **Non-arm parts** + `JointPoseApplier` / `PostProcessArmElevation`: odd combinations possible; note issues for foreshortening strategy work.
- **Per-entity** inspector for monsters: new state + `DrawWithPose` plumbing.
- **PageUp** if a future UI screen uses PageUp while creature debug is on — retest gate.

---

## Progress log

| Date | Note |
|------|------|
| *(add rows as you implement)* | |

---

## Related documents

- `foreshortening-context-summary.md` — pose / renderer pipeline.
- `implementation-plan-whole-body-foreshortening.md` — broader foreshortening roadmap (if present).
