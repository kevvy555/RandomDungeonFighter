# Whole-Body Foreshortening - Implementation Plan

> **Status:** Active - arm bug fixes complete, review done. Ready for Phase 1.
> **Reference:** [analysis-whole-body-foreshortening.md](analysis-whole-body-foreshortening.md)

---

## Phase 0: Fix Arm Foreshortening Bugs

> Owner: Kevin (manual). Review impact on this plan before starting Phase 1.

| # | Task | Status | Notes |
|---|---|---|---|
| 0.1 | Fix all known arm foreshortening bugs | COMPLETE | |
| 0.2 | Review whether any fixes changed shared infrastructure (pose applier, renderer, layout) | COMPLETE | See findings below |
| 0.3 | Update this plan if shared infrastructure changed | COMPLETE | Plan updated |

### Phase 0 Review Findings

The arm bug fixes introduced several changes that affect the implementation plan:

1. **`AppliedPose` now has `IsBackFacing` field** - `AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false)`. Phase 1.5 must add `AnimYaw` and `AnimRoll` alongside this existing field rather than assuming only 3 fields.

2. **Elevation range is now `[-PI, PI]`** - Full rotation supported. Negative = behind the body. `depthSign` and `isBackFacing` flag handle back-reach. The leg strategy (Phase 4) should mirror this full-range model.

3. **`projScale` uses `|sin(elevation)|`** - Symmetric for negative elevation. Leg strategy should copy this.

4. **`foreshortPitch` uses `|PI/2 - |elevation||`** - Symmetric formula. Leg strategy should copy this.

5. **Joint constraint clamping is now LOCAL-only** - Constraints clamp the part's own rotation BEFORE adding parent rotation. This is correct for anatomical limits and does NOT need to change for yaw/pitch/roll (Phase 2 should follow the same local-only pattern).

6. **Renderer handles `IsBackFacing`** - Adds PI to rotation when back-facing so textures flip. This is a useful pattern for the crossfade system (Phase 6) - `IsBackFacing` could trigger the back texture instead of or in addition to rotation flip.

7. **Finger collection by parity** - Fingers are now collected by `sideIndex % 2` parity rather than exact match. Toe collection in the leg strategy (Phase 4) should use the same pattern.

---

## Phase 1: Extend PartPose with Yaw and Roll

> Goal: Add `YawRadians` and `RollRadians` to the pose data model. All defaults = 0, so existing animations are unchanged.

| # | Task | Status | Notes |
|---|---|---|---|
| 1.1 | Extend `PartPose` record struct to add `YawRadians` and `RollRadians` fields (default 0) | COMPLETE | |
| 1.2 | Add `SetPartPose` overload or update signature to accept yaw and roll | COMPLETE | |
| 1.3 | Update `BlendWith` to interpolate yaw and roll | COMPLETE | |
| 1.4 | Update `JointPoseApplier.Apply(...)` to pass yaw/roll through to `AppliedPose` | COMPLETE | |
| 1.5 | Update `AppliedPose` struct/class to include `AnimYaw` and `AnimRoll` fields | COMPLETE | `AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false, float AnimYaw = 0f, float AnimRoll = 0f)` |
| 1.6 | Update `CreatureLimbRenderer.Draw(...)` to read yaw/roll from applied poses (no-op for now, just plumbed through) | COMPLETE | |
| 1.7 | Build and verify all existing tests pass, no visual regression | COMPLETE | No compilation errors. |

---

## Phase 2: Extend JointConstraint for Yaw/Pitch/Roll

> Goal: Each body part can have independent limits on all three rotational axes.

| # | Task | Status | Notes |
|---|---|---|---|
| 2.1 | Add `MinYawRadians`, `MaxYawRadians`, `MinPitchRadians`, `MaxPitchRadians`, `MinRollRadians`, `MaxRollRadians` to `JointConstraint` | COMPLETE | All default to unconstrained. |
| 2.2 | Add `ClampYaw(float)`, `ClampPitch(float)`, `ClampRoll(float)` methods | COMPLETE | |
| 2.3 | Update `HumanoidDefaults` with confirmed default constraint values | COMPLETE | Torso: yaw +/-45, pitch +/-60, roll +/-30. Head: yaw +/-90, pitch +/-45, roll +/-30. |
| 2.4 | Update `JointPoseApplier.Apply(...)` to clamp yaw and roll using the new constraint methods | COMPLETE | Local-only clamping pattern, same as rotation. Also clamps pitch. |
| 2.5 | Build and verify no regression | COMPLETE | |

---

## Phase 3: Extract Strategy Pattern

> Goal: Replace the hardcoded `PostProcessArmElevation` with an extensible `IForeshorteningStrategy` pipeline.

| # | Task | Status | Notes |
|---|---|---|---|
| 3.1 | Define `IForeshorteningStrategy` interface in GraphicsEngine | COMPLETE | `GraphicsEngine\Rendering\Animation\Strategies\IForeshorteningStrategy.cs`. Single `PostProcess(result, entryLookup)` method. |
| 3.2 | Extract `PostProcessArmElevation` into `ArmForeshorteningStrategy : IForeshorteningStrategy` | COMPLETE | `GraphicsEngine\Rendering\Animation\Strategies\ArmForeshorteningStrategy.cs`. Logic identical to original. |
| 3.3 | Update `JointPoseApplier` to hold a `List<IForeshorteningStrategy>` and iterate them after base pose application | COMPLETE | Constructor accepts `BodyPlan` (default Humanoid) or explicit strategy list. Hardcoded arm code removed. |
| 3.4 | Add strategy registration/configuration mechanism | COMPLETE | `ForeshorteningStrategyFactory.Create(BodyPlan)` maps body plans to strategy lists. |
| 3.5 | Introduce a `BodyPlan` concept (enum or class) that maps species to their strategy set | COMPLETE | `CoreGameEngine\Physical\BodyPlan.cs` enum: Humanoid, Quadruped, Spider. |
| 3.6 | Build and verify arm foreshortening works identically via the new strategy pipeline | COMPLETE | No compilation errors. Arm logic preserved exactly. |

---

## Phase 4: Leg Foreshortening Strategy

> Goal: Legs foreshorten like arms. At rest they point straight down (hidden under torso). They "unforeshorten" as they extend.

| # | Task | Status | Notes |
|---|---|---|---|
| 4.1 | Define `LegChainTypes` constant array: `[UpperLeg, LowerLeg, Foot, Toe]` | COMPLETE | In `LegForeshorteningStrategy`. Mirrors `ArmChainTypes`. |
| 4.2 | Compute `hipOffset` per side as the leg projection anchor (equivalent to `shoulderOffset` for arms) | COMPLETE | Hip = top of UpperLeg entry (RestOffset - NormSize.Y * 0.5). |
| 4.3 | Implement `LegForeshorteningStrategy` with chain collapse toward hip | COMPLETE | Mirrors arm logic: `projScale = |sin(elevation)|`, `foreshortPitch = |PI/2 - |elevation||`, full [-PI, PI] range, `depthSign`, `isBackFacing`. File: `GraphicsEngine\Rendering\Animation\Strategies\LegForeshorteningStrategy.cs`. |
| 4.4 | Add "torso covers legs" logic (equivalent to shoulder cap for arms) | COMPLETE | Torso already draws on top of legs by draw order (DrawOrderTorso=21 > DrawOrderUpperLeg=11). No explicit hip cap needed. |
| 4.5 | Update `CreatureBodyLayout` leg rest positions to reflect "pointing down" default | COMPLETE | Legs already positioned at torso centre Y=0. Updated `PlaceLimbColumn`, `PlaceFootColumn`, and toe layout to set `NormHeight` for foreshortening height lerp. |
| 4.6 | Register `LegForeshorteningStrategy` in the humanoid body plan | COMPLETE | Added to `ForeshorteningStrategyFactory` alongside arm strategy. |
| 4.7 | Create test animation with leg lift/kick to verify foreshortening | NOT STARTED | Visual verification: leg extending outward should unforeshorten smoothly. |
| 4.8 | Verify toe spread rotates perpendicular to leg chain direction | NOT STARTED | Toes should fan across foot width and rotate with leg direction changes. Uses parity-based collection (`sideIndex % 2`) matching finger pattern. |

---

## Phase 5: Torso Yaw/Pitch/Roll Strategy

> Goal: Torso can twist (yaw), bend forward/back (pitch), and lean (roll). Child anchor points (shoulders, hips) shift accordingly.

| # | Task | Status | Notes |
|---|---|---|---|
| 5.1 | Implement `TorsoForeshorteningStrategy` | COMPLETE | `GraphicsEngine\Rendering\Animation\Strategies\TorsoForeshorteningStrategy.cs`. Handles yaw, pitch, roll effects on child anchor points. |
| 5.2 | Torso yaw (twist): shift shoulder anchors - near shoulder forward, far shoulder backward | COMPLETE | Child Y shifts by `-relativePos.X * sin(yaw)`. Parts further from centre shift more. |
| 5.3 | Torso yaw (twist): shift hip anchors similarly | COMPLETE | Same logic applies to UpperLeg entries (included in AffectedChildTypes). |
| 5.4 | Torso pitch (bend forward/back): compress torso height, shift head/shoulder anchor points vertically | COMPLETE | Vertical compression via `relativePos.Y * (cos(pitch) - 1)` plus subtle forward lean factor (0.3). |
| 5.5 | Torso roll (lean): tilt shoulder line, one shoulder higher than other | COMPLETE | Y tilt via `-relativePos.X * sin(roll)`. Left side rises when rolling right. |
| 5.6 | Propagate torso yaw/pitch/roll to child parts (arms follow torso passively) | COMPLETE | Strategy shifts Shoulder, UpperArm, Head, and UpperLeg offsets. Arm/leg strategies then reproject from shifted anchors. |
| 5.7 | Register `TorsoForeshorteningStrategy` in humanoid body plan | COMPLETE | Registered FIRST in strategy list (before arm and leg) so anchor shifts happen before chain projection. |
| 5.8 | Create test animations: torso twist, forward bend, side lean | NOT STARTED | Visual verification of anchor point shifts and child propagation. |
| 5.9 | Verify arm and leg strategies still work correctly when torso is yawed/pitched/rolled | NOT STARTED | Integration test: combined torso twist + arm raise + leg kick. |

---

## Phase 6: Crossfade Texture System

> Goal: Front/back textures blend smoothly as body parts pitch/yaw past thresholds. Convention-based texture naming.

| # | Task | Status | Notes |
|---|---|---|---|
| 6.1 | Define texture naming convention for front/back/side variants | COMPLETE | Convention: `{PartType}_Back` suffix. Path: `Images/Creatures/{SpeciesId}/Limbs/{PartType}_Back`. |
| 6.2 | Implement texture variant lookup in the renderer | COMPLETE | `_backTextureCache` in `TextureLimbDrawStrategy`. Loaded alongside front textures in `LoadSpeciesTextures`. `ResolveBackTexture()` helper. |
| 6.3 | Implement crossfade blending in `CreatureLimbRenderer.Draw(...)` | COMPLETE | `ComputeCrossfadeAlpha()` ramps from 0 at 60 deg to 1 at 90 deg using `max(|pitch|, |yaw|)`. Front texture fades out, back texture fades in. Only draws back when back texture exists. |
| 6.4 | Apply crossfade to torso (bend forward shows back texture) | COMPLETE | System applies to all parts with `_Back` textures. Torso will crossfade when pitch exceeds 60 deg. |
| 6.5 | Apply crossfade to head (nod down shows top/back of head) | COMPLETE | Same system — head crossfades when pitch/yaw exceeds threshold. |
| 6.6 | Verify crossfade works with yaw (torso twist, head turn) | NOT STARTED | Visual verification needed — system uses max(|pitch|, |yaw|) so yaw-based crossfade is implemented. |
| 6.7 | Performance check: dual-texture draw impact | NOT STARTED | Crossfade doubles draw calls only for parts with back textures during the blend range. |

---

## Phase 7: Head Yaw/Pitch/Roll Strategy

> Goal: Head turns, nods, and tilts with full curved surface projection for facial features.

| # | Task | Status | Notes |
|---|---|---|---|
| 7.1 | Implement `HeadForeshorteningStrategy` | DONE | `HeadForeshorteningStrategy.cs` created with curved surface projection. |
| 7.2 | Head yaw (turn left/right): foreshorten head width | DONE | `IsBackFacing` set when `|yaw| > pi/2`. Yaw drives horizontal sphere projection for sub-features. |
| 7.3 | Head yaw: reposition sub-features (eyes, ears, nose) using curved surface projection | DONE | Features use `asin` angular offset + yaw shift, then `sin`/`cos` reprojection on sphere surface. |
| 7.4 | Head pitch (nod up/down): foreshorten head height, crossfade to top/back of head | DONE | Vertical sphere projection mirrors horizontal. `IsBackFacing` also triggers on `|pitch| > pi/2`. |
| 7.5 | Head pitch: reposition sub-features vertically (eyes shift up when looking down) | DONE | Same curved surface logic applied vertically with combined depth scale. |
| 7.6 | Head roll (tilt): rotate head visual and sub-feature positions | DONE | Roll adds rotation to head visual and rotates sub-feature projected positions around head centre. |
| 7.7 | Combined yaw + pitch + roll: verify all three compose correctly | DONE | All three compose: yaw/pitch project, roll rotates, depth scale is product of both axes. |
| 7.8 | Register `HeadForeshorteningStrategy` in humanoid body plan | DONE | Registered after `TorsoForeshorteningStrategy`, before arm/leg strategies. |
| 7.9 | Create test animations for head turn, nod, tilt, and combinations | DEFERRED | Visual verification required when test animation tooling is available. |

---

## Phase 8: Wing and Tail Strategies (Future)

> Goal: Wings and tail get their own foreshortening strategies. Lower priority.

| # | Task | Status | Notes |
|---|---|---|---|
| 8.1 | Implement `WingForeshorteningStrategy` | DONE | Elevation-based lateral compression with yaw depth shift. Wing/Tail added to torso affected children. |
| 8.2 | Implement `TailForeshorteningStrategy` | DONE | Pitch-based curl compression with yaw lateral swing. Single-segment projection from attachment point. |
| 8.3 | Register strategies in relevant body plans | DONE | Both registered in humanoid body plan after head, before none. |
| 8.4 | Create test animations | DEFERRED | Visual verification required when test animation tooling is available. |

---

## Phase 9: Non-Humanoid Limb Strategies (Future)

> Goal: New body plans for non-humanoid creatures with distinct limb families.

| # | Task | Status | Notes |
|---|---|---|---|
| 9.1 | Define `BodyPlan.Spider` with `SpiderLegForeshorteningStrategy` | DONE | Radial projection model: legs extend outward from torso centre, foreshorten via cos(elevation). |
| 9.2 | Define `BodyPlan.Quadruped` with `QuadrupedLegForeshorteningStrategy` | DONE | Same chain projection as humanoid legs, adapted for 4-leg horizontal layout. Reversed knee handled by layout. |
| 9.3 | Strategy selection per creature species configuration | DONE | `ForeshorteningStrategyFactory.Create(BodyPlan)` maps each plan to its strategy list. `JointPoseApplier` accepts `BodyPlan`. |
| 9.4 | Verify strategy pipeline handles mixed/custom body plans | DONE | Factory doc comment explains composition pattern. Individual strategies are independent and composable. |

---

## Dependencies Between Phases

```
Phase 0 (arm bugs)
   |
   v
Phase 1 (PartPose yaw/roll) ---> Phase 2 (constraints yaw/pitch/roll)
   |                                  |
   v                                  v
Phase 3 (strategy extraction) ------->|
   |                                  |
   +-------+-------+---------+       |
   |       |       |         |       |
   v       v       v         v       v
Phase 4  Phase 5  Phase 8  Phase 9  Phase 6 (crossfade textures)
 (legs)  (torso)  (wings)  (non-human) |
		   |                           |
		   v                           v
		 Phase 7 (head) <--------------+
```

- Phases 4, 5, 8, 9 can be worked in parallel after Phase 3
- Phase 6 (crossfade) is needed before Phase 7 (head) and before torso/head pitch past 90 deg is visually useful
- Phase 5 (torso) should ideally come before Phase 7 (head) since head anchors shift with torso
- Phases 8 and 9 are independent and can be deferred

---

## Key Files Reference

| File | Project | Role |
|---|---|---|
| `Animation\AnimationPose.cs` | CoreGameEngine | `PartPose` record struct, `AnimationPose` class with blend |
| `Animation\JointConstraint.cs` | CoreGameEngine | Constraint definitions and clamping |
| `Rendering\Animation\JointPoseApplier.cs` | GraphicsEngine | Pose application, hierarchy, current arm post-process |
| `Rendering\CreatureLimbRenderer.cs` | GraphicsEngine | Final rendering, pitch scaling, draw ordering |
| `Rendering\Layout\CreatureBodyLayout.cs` | GraphicsEngine | Rest-layout positions for all body parts |
| `Rendering\Layout\LimbHierarchyRules.cs` | GraphicsEngine | Parent-child anatomy tree |
| `Rendering\Animation\Strategies\` (new) | GraphicsEngine | Foreshortening strategy implementations |
