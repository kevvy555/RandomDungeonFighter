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
| 1.1 | Extend `PartPose` record struct to add `YawRadians` and `RollRadians` fields (default 0) | NOT STARTED | File: `CoreGameEngine\Animation\AnimationPose.cs`. Current: `PartPose(float RotationRadians, float OffsetX, float OffsetY, float PitchRadians = 0f)`. Add two new defaulted params. |
| 1.2 | Add `SetPartPose` overload or update signature to accept yaw and roll | NOT STARTED | File: `CoreGameEngine\Animation\AnimationPose.cs`. Update `SetPartPose(...)` to pass yaw/roll through. Keep backward compatible with defaults. |
| 1.3 | Update `BlendWith` to interpolate yaw and roll | NOT STARTED | File: `CoreGameEngine\Animation\AnimationPose.cs`. Blend yaw and roll the same way rotation and pitch are blended. |
| 1.4 | Update `JointPoseApplier.Apply(...)` to pass yaw/roll through to `AppliedPose` | NOT STARTED | File: `GraphicsEngine\Rendering\Animation\JointPoseApplier.cs`. `AppliedPose` needs yaw/roll fields. Propagate from `PartPose` through hierarchy accumulation. |
| 1.5 | Update `AppliedPose` struct/class to include `AnimYaw` and `AnimRoll` fields | NOT STARTED | Current: `AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false)`. Add `AnimYaw` and `AnimRoll` with defaults of 0. Defined in `JointPoseApplier.cs`. |
| 1.6 | Update `CreatureLimbRenderer.Draw(...)` to read yaw/roll from applied poses (no-op for now, just plumbed through) | NOT STARTED | File: `GraphicsEngine\Rendering\CreatureLimbRenderer.cs`. Read the new fields but don't change rendering yet. |
| 1.7 | Build and verify all existing tests pass, no visual regression | NOT STARTED | All defaults are 0, so nothing should change visually. |

---

## Phase 2: Extend JointConstraint for Yaw/Pitch/Roll

> Goal: Each body part can have independent limits on all three rotational axes.

| # | Task | Status | Notes |
|---|---|---|---|
| 2.1 | Add `MinYawRadians`, `MaxYawRadians`, `MinPitchRadians`, `MaxPitchRadians`, `MinRollRadians`, `MaxRollRadians` to `JointConstraint` | NOT STARTED | File: `CoreGameEngine\Animation\JointConstraint.cs`. Defaults should be unconstrained (`float.MinValue` / `float.MaxValue`) for backward compat. |
| 2.2 | Add `ClampYaw(float)`, `ClampPitch(float)`, `ClampRoll(float)` methods | NOT STARTED | Mirror existing `Clamp(float rotation)` pattern. |
| 2.3 | Update `HumanoidDefaults` with confirmed default constraint values | NOT STARTED | Torso yaw: +/-45 deg, roll: +/-30 deg. Head yaw: +/-90 deg, roll: +/-30 deg, pitch: +/-45 deg. Convert to radians. |
| 2.4 | Update `JointPoseApplier.Apply(...)` to clamp yaw and roll using the new constraint methods | NOT STARTED | Currently clamps LOCAL rotation only via `constraint.Clamp(poseRotation)` before adding parent rotation. Follow same local-only pattern for yaw and roll clamping. |
| 2.5 | Build and verify no regression | NOT STARTED | New constraints have permissive defaults so existing behaviour unchanged. |

---

## Phase 3: Extract Strategy Pattern

> Goal: Replace the hardcoded `PostProcessArmElevation` with an extensible `IForeshorteningStrategy` pipeline.

| # | Task | Status | Notes |
|---|---|---|---|
| 3.1 | Define `IForeshorteningStrategy` interface in GraphicsEngine | NOT STARTED | Methods: `bool CanHandle(BodyPartType rootType)`, `void PostProcess(...)`. Exact signature TBD based on current `PostProcessArmElevation` params. |
| 3.2 | Extract `PostProcessArmElevation` into `ArmForeshorteningStrategy : IForeshorteningStrategy` | NOT STARTED | Move code, no logic changes. File: new class in `GraphicsEngine\Rendering\Animation\Strategies\`. |
| 3.3 | Update `JointPoseApplier` to hold a `List<IForeshorteningStrategy>` and iterate them after base pose application | NOT STARTED | Replace the direct `PostProcessArmElevation(...)` call with strategy iteration. |
| 3.4 | Add strategy registration/configuration mechanism | NOT STARTED | For now, `JointPoseApplier` gets strategies via constructor injection or a factory. Humanoid body plan registers `ArmForeshorteningStrategy` by default. |
| 3.5 | Introduce a `BodyPlan` concept (enum or class) that maps species to their strategy set | NOT STARTED | File: `CoreGameEngine` (engine-agnostic). E.g., `BodyPlan.Humanoid` -> arm strategy. Future: `BodyPlan.Spider`, `BodyPlan.Quadruped`. |
| 3.6 | Build and verify arm foreshortening works identically via the new strategy pipeline | NOT STARTED | Visual regression test - arms must look exactly the same as before extraction. |

---

## Phase 4: Leg Foreshortening Strategy

> Goal: Legs foreshorten like arms. At rest they point straight down (hidden under torso). They "unforeshorten" as they extend.

| # | Task | Status | Notes |
|---|---|---|---|
| 4.1 | Define `LegChainTypes` constant array: `[UpperLeg, LowerLeg, Foot, Toe]` | NOT STARTED | In `LegForeshorteningStrategy`. Mirror `ArmChainTypes`. |
| 4.2 | Compute `hipOffset` per side as the leg projection anchor (equivalent to `shoulderOffset` for arms) | NOT STARTED | Hip position comes from layout. The torso covers legs at rest, so hip offset is where the leg chain originates. |
| 4.3 | Implement `LegForeshorteningStrategy` with chain collapse toward hip | NOT STARTED | Mirror arm logic: `projScale = |sin(elevation)|`, `foreshortPitch = |PI/2 - |elevation||`, full [-PI, PI] elevation range, `depthSign` for back-facing, `isBackFacing` flag. Directional projection via `chainDir`, lateral toe spread via `perpDir`. |
| 4.4 | Add "torso covers legs" logic (equivalent to shoulder cap for arms) | NOT STARTED | Torso draw order should cover leg roots when legs are at rest (foreshortened down). Similar to shoulder cap at 80% height. |
| 4.5 | Update `CreatureBodyLayout` leg rest positions to reflect "pointing down" default | NOT STARTED | File: `GraphicsEngine\Rendering\Layout\CreatureBodyLayout.cs`. Legs at rest should be positioned as fully foreshortened under the torso. |
| 4.6 | Register `LegForeshorteningStrategy` in the humanoid body plan | NOT STARTED | Add to strategy list alongside arm strategy. |
| 4.7 | Create test animation with leg lift/kick to verify foreshortening | NOT STARTED | Visual verification: leg extending outward should unforeshorten smoothly. |
| 4.8 | Verify toe spread rotates perpendicular to leg chain direction | NOT STARTED | Toes should fan across foot width and rotate with leg direction changes. Use parity-based collection (`sideIndex % 2`) matching the finger pattern from arm strategy. |

---

## Phase 5: Torso Yaw/Pitch/Roll Strategy

> Goal: Torso can twist (yaw), bend forward/back (pitch), and lean (roll). Child anchor points (shoulders, hips) shift accordingly.

| # | Task | Status | Notes |
|---|---|---|---|
| 5.1 | Implement `TorsoForeshorteningStrategy` | NOT STARTED | New class in `GraphicsEngine\Rendering\Animation\Strategies\`. |
| 5.2 | Torso yaw (twist): shift shoulder anchors - near shoulder forward, far shoulder backward | NOT STARTED | Shoulder X positions shift based on `sin(yaw)`. Amount is configurable per creature proportions. |
| 5.3 | Torso yaw (twist): shift hip anchors similarly | NOT STARTED | Hip points mirror shoulder shift logic. |
| 5.4 | Torso pitch (bend forward/back): compress torso height, shift head/shoulder anchor points vertically | NOT STARTED | Bending forward: torso height shrinks, head moves down and forward. |
| 5.5 | Torso roll (lean): tilt shoulder line, one shoulder higher than other | NOT STARTED | Shoulder Y positions shift based on `sin(roll)`. |
| 5.6 | Propagate torso yaw/pitch/roll to child parts (arms follow torso passively) | NOT STARTED | Arm shoulder anchors move with torso. Arms themselves don't have independent yaw. |
| 5.7 | Register `TorsoForeshorteningStrategy` in humanoid body plan | NOT STARTED | |
| 5.8 | Create test animations: torso twist, forward bend, side lean | NOT STARTED | Visual verification of anchor point shifts and child propagation. |
| 5.9 | Verify arm and leg strategies still work correctly when torso is yawed/pitched/rolled | NOT STARTED | Integration test: combined torso twist + arm raise + leg kick. |

---

## Phase 6: Crossfade Texture System

> Goal: Front/back textures blend smoothly as body parts pitch/yaw past thresholds. Convention-based texture naming.

| # | Task | Status | Notes |
|---|---|---|---|
| 6.1 | Define texture naming convention for front/back/side variants | NOT STARTED | Convention-based (e.g., `_front`, `_back` suffixes). Document in asset pipeline. |
| 6.2 | Implement texture variant lookup in the renderer | NOT STARTED | Given a base texture name, find front/back variants. Cache lookups. |
| 6.3 | Implement crossfade blending in `CreatureLimbRenderer.Draw(...)` | NOT STARTED | Draw both textures with alpha blending. Fade starts at ~60 deg, completes at ~90 deg. Configurable threshold. |
| 6.4 | Apply crossfade to torso (bend forward shows back texture) | NOT STARTED | First body part to use the system. Verify with torso pitch animation. |
| 6.5 | Apply crossfade to head (nod down shows top/back of head) | NOT STARTED | Head pitch crossfade. |
| 6.6 | Verify crossfade works with yaw (torso twist, head turn) | NOT STARTED | Side views should crossfade based on yaw angle as well as pitch. |
| 6.7 | Performance check: dual-texture draw impact | NOT STARTED | Crossfade doubles draw calls for affected parts. Verify acceptable performance. |

---

## Phase 7: Head Yaw/Pitch/Roll Strategy

> Goal: Head turns, nods, and tilts with full curved surface projection for facial features.

| # | Task | Status | Notes |
|---|---|---|---|
| 7.1 | Implement `HeadForeshorteningStrategy` | NOT STARTED | New class in `GraphicsEngine\Rendering\Animation\Strategies\`. |
| 7.2 | Head yaw (turn left/right): foreshorten head width | NOT STARTED | Head width compresses as `cos(yaw)`. Face texture crossfades to back-of-head. |
| 7.3 | Head yaw: reposition sub-features (eyes, ears, nose) using curved surface projection | NOT STARTED | Features follow the surface of a sphere/cylinder. Far-side features compress toward centre, near-side features spread. |
| 7.4 | Head pitch (nod up/down): foreshorten head height, crossfade to top/back of head | NOT STARTED | Looking down shows top of head. Looking up shows chin/neck. |
| 7.5 | Head pitch: reposition sub-features vertically (eyes shift up when looking down) | NOT STARTED | Same curved surface logic applied vertically. |
| 7.6 | Head roll (tilt): rotate head visual and sub-feature positions | NOT STARTED | Simpler than yaw/pitch - primarily a rotation with mild width foreshortening. |
| 7.7 | Combined yaw + pitch + roll: verify all three compose correctly | NOT STARTED | Head turned left and looking down should show top-left of head with correct feature placement. |
| 7.8 | Register `HeadForeshorteningStrategy` in humanoid body plan | NOT STARTED | |
| 7.9 | Create test animations for head turn, nod, tilt, and combinations | NOT STARTED | Visual verification of feature placement and crossfade. |

---

## Phase 8: Wing and Tail Strategies (Future)

> Goal: Wings and tail get their own foreshortening strategies. Lower priority.

| # | Task | Status | Notes |
|---|---|---|---|
| 8.1 | Implement `WingForeshorteningStrategy` | NOT STARTED | Similar to arm elevation model. Wing up = foreshortened, wing spread = full width. |
| 8.2 | Implement `TailForeshorteningStrategy` | NOT STARTED | Multi-segment chain projection for curling and elevation. |
| 8.3 | Register strategies in relevant body plans | NOT STARTED | |
| 8.4 | Create test animations | NOT STARTED | |

---

## Phase 9: Non-Humanoid Limb Strategies (Future)

> Goal: New body plans for non-humanoid creatures with distinct limb families.

| # | Task | Status | Notes |
|---|---|---|---|
| 9.1 | Define `BodyPlan.Spider` with `SpiderLegForeshorteningStrategy` | NOT STARTED | Arthropod joint angles, 8-leg layout, different rest positions. |
| 9.2 | Define `BodyPlan.Quadruped` with `QuadrupedLegForeshorteningStrategy` | NOT STARTED | Reversed knee, four-leg layout, dog/horse anatomy. |
| 9.3 | Strategy selection per creature species configuration | NOT STARTED | Species definition maps to a `BodyPlan` which provides the strategy set. |
| 9.4 | Verify strategy pipeline handles mixed/custom body plans | NOT STARTED | E.g., centaur = humanoid torso + quadruped legs. |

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
