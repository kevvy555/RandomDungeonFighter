# Whole-Body Foreshortening Analysis

> **Revision 3** - All design questions resolved. Plan finalised pending arm bug fixes.

---

## 0. Design Decisions (Confirmed)

| Decision | Answer |
|---|---|
| **Terminology** | Adopt **Yaw, Pitch, Roll** as the standard terms. All body parts *can* have all three, but initially only Head, Torso, Legs, and Whole Body will use all three. Arms follow the torso passively. |
| **Pose data model** | `PartPose` will be extended with `YawRadians` and `RollRadians` fields (default 0, backward compatible). |
| **Front/back textures** | New textures exist for back-of-head, back-of-torso, chest, face, and other angles. **Crossfade** is the chosen rendering approach. |
| **Joint constraints** | Keep constraint system as-is. Constraints already exist for head (+/-90 deg) and can be adjusted per part. Full range comes from combining constrained joints (head turn + torso twist). |
| **Leg rest position** | Legs at rest point straight down (fully foreshortened, like arms). Legs "unforeshorten" as they extend outward, mirroring how arms work from the shoulder. The torso covers the legs at rest, just as the shoulder covers the arm. |
| **Limb group strategy** | Each limb family (arms, legs, torso, head) has its own strategy with its own logic. Strategies are configured per species. Adding a new creature type means adding/selecting different strategy groups. |
| **Anchor shift** | Configurable per creature size/proportions. |
| **Default pitch** | `pitch = 0` means current behaviour; existing animations unchanged. Same for yaw and roll defaults of 0. |
| **Yaw/Roll constraints** | Confirmed starting values: Torso yaw +/-45 deg, torso roll +/-30 deg, head yaw +/-90 deg, head roll +/-30 deg, head pitch +/-45 deg. Tunable per creature. |
| **Texture naming** | Convention-based naming in the asset pipeline (e.g., `_front`, `_back` suffixes or equivalent). |
| **Whole-body rotation** | Whole Body is the existing global creature facing rotation. No limbs move - it is just the player turning to a new facing direction. Already implemented. Not a foreshortening concern. |
| **Head feature repositioning** | Full curved surface projection for facial features during head yaw/pitch/roll. Will implement and evaluate visually. |
| **Arm bug fix timing** | User will fix arm bugs first, then update this plan if anything changes. |

### Bug-Fix-First Decision

**User question:** Should existing arm foreshortening bugs be fixed before building other body part strategies?

**Recommendation: Yes, fix arm bugs first.** Here is why:

1. **Shared infrastructure** - While each limb family will have its own strategy class, they all share core infrastructure: the `JointPoseApplier` pipeline, the `AppliedPose` data flow, the renderer's pitch/yaw/roll scaling, and the crossfade draw logic. Bugs in this shared layer will affect every strategy.

2. **The arm is the reference implementation** - When building leg/torso/head strategies, developers will pattern-match against the arm strategy. If the arm has known bugs, those patterns get copied into new code.

3. **Strategy extraction is the first step anyway** - The first implementation task is extracting `PostProcessArmElevation` into an `IForeshorteningStrategy`. This refactor is the natural time to fix bugs in that code, before it becomes the template.

4. **Some bugs may be in shared code** - If a bug is in the renderer's pitch scaling or in the pose applier's pivot accumulation, it affects all body parts regardless of strategy. Fixing it now means fixing it once.

**Suggested approach:** Fix known arm bugs *during* the strategy extraction step. The arm strategy should be clean and correct before it serves as the pattern for legs, torso, and head.

---

## 1. Current State Summary

### What Exists Today

The animation pipeline flows through three stages:

1. **Pose Definition** (`AnimationPose` / `PartPose`) - Each part gets four degrees of freedom: `RotationRadians`, `OffsetX`, `OffsetY`, `PitchRadians`.
2. **Pose Application** (`JointPoseApplier.Apply(...)`) - Hierarchical pivot accumulation, optional joint constraint clamping, then arm-specific post-processing.
3. **Rendering** (`CreatureLimbRenderer.Draw(...)`) - Converts applied poses to screen positions, applies a generic pitch-based height scale (`pixelHeight *= cos(|pitch|)`), draws with facing-angle rotation.

### The Arm Foreshortening Model (Reference Implementation)

`PostProcessArmElevation` is currently the **only** limb-family-specific foreshortening pass. It works as follows:

| Concept | How It Works |
|---|---|
| **Elevation input** | `AnimPitch` on the UpperArm drives the entire arm chain. `AnimRotation` is treated as compass direction only (orthogonal). |
| **Position collapse** | Parts project toward the shoulder as elevation drops. `projScale = sin(elevation)` collapses chain distance. |
| **Directional projection** | `chainDir = (sin(rot), -cos(rot))` rotates the chain in the compass direction. |
| **Lateral preservation** | Perpendicular offset (`perpDir`) keeps finger spread and hand width rotating correctly with the arm. |
| **Pitch output** | `foreshortPitch = PI/2 - min(elevation, PI/2)` is written to `AppliedPose.AnimPitch` so the renderer scales height. |
| **Shoulder cap** | Shoulder pitch is capped at `arccos(0.8)` so it never shrinks below 80% height. |

**Key design qualities:** One elevation angle drives the whole chain. Position and visual height are coupled. Lateral offsets are preserved perpendicular to chain direction. The shoulder gets its own inverse-foreshortening rule.

### Everything Else (Generic Path)

All non-arm parts (head, torso, legs, feet, toes) go through:
- Standard hierarchical pivot accumulation (rotation + offset inheritance from parent)
- Joint constraint clamping (if a constraint exists for that `BodyPartType`)
- Generic renderer pitch scaling: `pixelHeight *= cos(|animPitch|)` with a 0.1 floor

There is **no** equivalent of `PostProcessArmElevation` for any other limb family. Pitch values are passed through but there is no specialised reprojection of position, no chain-aware collapse, and no directional spread preservation.

---

## 2. Gap Analysis: What Each Body Region Is Missing

### 2.1 Legs and Feet

**Current state:** Legs are laid out at rest overlapping the torso centre (top-down view). `LayoutUpperLegs`, `LayoutLowerLegs`, `LayoutFeet`, `LayoutToes` place them with fixed X spread (`LegXSpread = 0.25`). Animation is basic pivot rotation with constraint clamping.

**Missing for full foreshortening:**

| Gap | Detail |
|---|---|
| No `PostProcessLegElevation` | Legs have no chain-aware position collapse. When a leg lifts (kick, step, knee raise), the chain should collapse toward the hip, mirroring how the arm collapses toward the shoulder. |
| No hip anchor point | Arms use a computed `shoulderOffset` as the projection origin. Legs need an equivalent `hipOffset` per side. |
| No directional projection | Leg kick direction (forward, backward, sideways) should rotate the chain projection vector, just as arm rotation drives `chainDir`. |
| Toe spread not perpendicular-preserved | Toes spread across the foot width but this spread is not rotated with leg direction. When the leg swings sideways, toes should fan perpendicular to the leg chain direction. |
| Foot orientation coupling | The foot is a flat surface that should foreshorten differently when the leg points toward/away from the viewer vs. sideways. Currently it gets the same generic pitch scaling as any other part. |

**Equivalent arm features to mirror:**
- `PostProcessArmElevation` -> `PostProcessLegElevation`
- `ArmChainTypes` -> `LegChainTypes = [UpperLeg, LowerLeg, Foot, Toe]`
- `shoulderOffset` -> `hipOffset`
- Lateral finger spread preservation -> lateral toe spread preservation

### 2.2 Head

**Current state:** Head is positioned above the torso via `LayoutHeads`. It receives standard pivot rotation and constraint clamping (Head: +/-90 degrees). Sub-parts (eyes, ears, nose, antenna, mandible) are positioned relative to head centre.

**Missing for full foreshortening:**

| Gap | Detail |
|---|---|
| No head turn foreshortening | When the head turns left/right, the face should foreshorten (width narrows) and features on the far side should compress toward centre while near-side features spread. Currently rotation just spins the head sprite. |
| No head tilt (nod) foreshortening | Looking up should show more of the underside of the chin / less of the top of the head. Looking down should show the top/back of the head and hide the face. This needs a front/back face texture swap or a pitch-driven feature repositioning system. |
| No sub-part depth repositioning | Eyes, ears, nose should shift position as the head turns. Far-side eye should move toward centre, near-side ear should become visible. Currently sub-parts are rigidly parented with no turn-aware offset adjustment. |
| Face vs. back-of-head swap | The system has no concept of showing a different visual for the back of the head when the creature faces away. |

**This is the most complex region** because head foreshortening involves feature repositioning, visibility toggling, and potentially texture swapping rather than just height/width scaling.

### 2.3 Chest / Torso

**Current state:** Torso is the root part at `(0, 0)`. It receives no animation post-processing. It is always drawn at full size with facing-angle rotation.

**Missing for full foreshortening:**

| Gap | Detail |
|---|---|
| No forward/backward bend | Bending forward should show the back (torso height compresses, back texture appears). Bending backward should show the chest/front face. This is analogous to head nod but for the whole torso. |
| No side twist | Torso twisting should narrow the visible width and shift child attachment points (shoulders move, hips rotate). Currently the torso is a rigid rectangle. |
| No front/back texture swap | Like the head, there is no mechanism to show a "back" view of the torso when the body bends forward past 90 degrees. |
| Child attachment point shift | When the torso bends or twists, shoulder anchor points and hip anchor points should move in 3D-projected space. Currently they are fixed rest positions. |

**Torso foreshortening is foundational** because every other part attaches to it. Torso pitch/twist must propagate to shift shoulder and hip anchor points, which in turn affect where arm and leg chains project from.

### 2.4 Shoulders

**Current state:** Shoulder caps already have inverse foreshortening in the arm post-process (capped at 80% minimum height). They sit at the arm attachment point.

**Missing:**

| Gap | Detail |
|---|---|
| Shoulder position should respond to torso twist | If the torso twists, the near shoulder should move forward and the far shoulder backward. Currently shoulders are at fixed rest positions. |
| No independent shoulder shrug | Shoulders have no independent elevation that would raise or lower the arm attachment point. |

### 2.5 Wings and Tail

**Current state:** Wings and tail are laid out by dedicated methods but receive only generic animation (rotation + pivot inheritance).

**Missing:**

| Gap | Detail |
|---|---|
| No wing elevation foreshortening | Wings are essentially arm-like chains and would benefit from a similar elevation model (wing up = foreshortened, wing spread = full width). |
| No tail chain projection | Tail could benefit from a multi-segment chain projection similar to arms/legs for curling and elevation. |

---

## 3. Architecture Observations

### 3.1 The Current Post-Process Model Is Not Extensible

`PostProcessArmElevation` is a single hardcoded method called at the end of `JointPoseApplier.Apply(...)`. Adding equivalent methods for legs, head, torso, wings, and tail would turn the applier into a monolithic switch-case of body-region-specific logic.

### 3.2 Suggested Architecture: Per-Limb-Family Foreshortening Strategies

Rather than growing `JointPoseApplier` indefinitely, the system should adopt a **strategy pattern** for foreshortening post-processing:

```
IForeshorteningStrategy
  + bool CanHandle(BodyPartType rootType)
  + void PostProcess(Dictionary<key, AppliedPose> result, Dictionary<key, LimbLayoutEntry> entries)

Implementations:
  - ArmForeshorteningStrategy      (current PostProcessArmElevation, extracted)
  - LegForeshorteningStrategy      (new, mirrors arm logic with hip anchor)
  - HeadForeshorteningStrategy     (new, handles turn/nod/feature repositioning)
  - TorsoForeshorteningStrategy    (new, handles bend/twist + child anchor shift)
  - WingForeshorteningStrategy     (future, wing elevation)
  - TailForeshorteningStrategy     (future, chain curl)
  - SpiderLegStrategy              (future, distinct joint angles for arthropod limbs)
  - QuadrupedLegStrategy           (future, dog/horse leg with reversed knee)
```

`JointPoseApplier` would hold a list of `IForeshorteningStrategy` instances and iterate them after the base pose application, replacing the current hardcoded `PostProcessArmElevation` call.

### 3.3 Pose Degrees of Freedom: Yaw, Pitch, Roll (Confirmed)

The current `PartPose` has four fields: `RotationRadians`, `OffsetX`, `OffsetY`, `PitchRadians`.

**Confirmed change:** Rename and extend to use standard **Yaw, Pitch, Roll** terminology. `PartPose` becomes:

| Field | Meaning | Default | Notes |
|---|---|---|---|
| `YawRadians` | Left/right turn (replaces current ambiguous `RotationRadians` for head/torso) | 0 | Head turn, torso twist |
| `PitchRadians` | Forward/backward tilt / elevation | 0 | Arm raise, leg lift, body bend forward/backward |
| `RollRadians` | Side-to-side tilt / lean (new) | 0 | Body lean, head tilt |
| `OffsetX` | Planar X displacement | 0 | Unchanged |
| `OffsetY` | Planar Y displacement | 0 | Unchanged |
| `RotationRadians` | Compass-plane spin (existing) | 0 | Arm/leg swing direction in the flat plane. Retained for limb chains. |

**Usage by body region:**

| Region | Yaw | Pitch | Roll | Rotation |
|---|---|---|---|---|
| Whole Body | Turn facing | Bend forward/back | Lean side | N/A (applied to all children) |
| Torso | Twist left/right | Bend forward/back | Lean side | N/A |
| Head | Look left/right | Nod up/down | Tilt side | N/A |
| Arms | N/A (follow torso) | Elevation (raise/lower) | N/A | Swing direction |
| Legs | N/A (follow torso) | Elevation (kick/step) | N/A | Swing direction |

Arms follow the torso passively for yaw/roll - they do not have their own yaw. This keeps the arm strategy simple and unchanged.

### 3.4 Front/Back Texture Crossfade (Confirmed)

**Chosen approach: Layered front/back with opacity crossfade.**

- New textures exist for back-of-head, back-of-torso, chest, face, and additional angles.
- Both front and back textures are drawn, with opacity blending as pitch approaches +/-90 degrees.
- This is a rendering concern that will live in the draw layer, likely as part of each limb family's draw strategy.
- The crossfade threshold and curve will need tuning - a suggestion is to begin fading at ~60 degrees and complete by ~90 degrees.

### 3.5 Joint Constraints (Confirmed - Keep As-Is)

Constraints remain active and are the mechanism for controlling range of motion. Full apparent range comes from combining constrained joints:

- **Look behind:** Head yaw (+/-90 deg) + torso yaw (+/-90 deg) = 180 deg total
- **High kick:** Upper leg pitch (constrained) + lower leg pitch (constrained) = full kick height
- **Deep bow:** Torso pitch (constrained) + head pitch (constrained) = head nearly touching ground

Constraints can be adjusted per creature type for different anatomical needs. The existing `JointConstraint` system already supports this via the per-`BodyPartType` dictionary - new constraint entries would be needed for yaw and roll limits.

**New constraint consideration:** Currently constraints only cover rotation. With yaw/pitch/roll, constraints need to support all three axes per body part. This means either:
- Extending `JointConstraint` to have `MinYaw/MaxYaw`, `MinPitch/MaxPitch`, `MinRoll/MaxRoll`
- Or having three separate constraint entries per part

---

## 4. Revised Implementation Priority

| Priority | Phase | Rationale |
|---|---|---|
| **0** | **Fix known arm foreshortening bugs** | Bugs may be in shared infrastructure (pose applier, renderer pitch scaling). Fix them before extracting the arm strategy so the extracted code is clean and correct. |
| **1** | **Extend `PartPose` with Yaw/Roll** | Add `YawRadians` and `RollRadians` to `PartPose` with defaults of 0. All existing animations continue to work unchanged. Rename internal references to use yaw/pitch/roll terminology. |
| **2** | **Extend `JointConstraint` for yaw/pitch/roll** | Add per-axis constraint support so each body part can have independent limits on all three rotational axes. |
| **3** | **Extract strategy pattern** | Refactor `PostProcessArmElevation` into `ArmForeshorteningStrategy` and establish the `IForeshorteningStrategy` pipeline. Configure strategies per species/body plan. |
| **4** | **Leg foreshortening strategy** | Mirror arm strategy with hip anchors. Legs at rest = foreshortened (pointing down). Torso covers legs like shoulder covers arm. Toe spread preserved perpendicular to leg chain direction. |
| **5** | **Torso yaw/pitch/roll strategy** | Torso twist shifts shoulder and hip anchor points. Torso pitch bends body forward/backward. Foundational for head and arm/leg anchor positioning. |
| **6** | **Crossfade texture system** | Build the front/back texture blending in the renderer. Needed before torso and head can visually pitch past 90 degrees. |
| **7** | **Head yaw/pitch/roll strategy** | Head turn foreshortens width, nod shows top/back of head with crossfade, tilt leans. Sub-features (eyes, ears) reposition based on yaw. |
| **8** | **Wing/tail strategies** | Lower priority. Wings use arm-like elevation. Tail uses chain projection. |
| **9** | **Non-humanoid strategies** | Spider legs, quadruped legs, etc. New strategy implementations per species body plan. |

---

## 5. Remaining Open Questions

All design questions have been answered (see Section 0). Phase 0 arm bug fixes are **complete**.

### Post-Bug-Fix Review (Completed)

The arm bug fixes changed shared infrastructure in ways that strengthen the plan:

1. **`AppliedPose` now has `IsBackFacing`** - The arm post-process sets this when elevation is negative (arm reaching behind). This pattern generalises well: legs, torso, and head strategies can all use it. The crossfade system (Phase 6) could use `IsBackFacing` to trigger back-texture rendering instead of the current rotation flip.

2. **Full elevation range `[-PI, PI]`** - Arms now support reaching behind the body. Legs and other chains should mirror this.

3. **Local-only constraint clamping** - Constraints now clamp the part's own rotation before adding parent rotation. This is the correct pattern for all axes (yaw, pitch, roll) and means Phase 2 can follow the same approach.

4. **No plan changes needed** - The bug fixes reinforced the existing plan rather than invalidating it. The only updates are noting the new `IsBackFacing` field in Phase 1.5 and ensuring Phase 4 mirrors the updated arm formulas.

---

## 6. Summary

The arm foreshortening system is a solid proof-of-concept. The confirmed design decisions give a clear path forward:

1. **Fix arm bugs first** (shared infrastructure + clean reference implementation)
2. **Extend the data model** (yaw/roll on `PartPose`, multi-axis constraints)
3. **Extract the strategy pattern** (one strategy per limb family, configured per species)
4. **Build out body regions** (legs, torso, crossfade textures, then head)
5. **Future-proof for non-humanoid types** (new strategies per body plan)

The key architectural insight is that each limb family operates as an independent group with its own foreshortening logic, but they all share the pose data model, the constraint system, and the renderer's crossfade/scaling infrastructure. Getting that shared infrastructure right (phases 0-2) is what makes all subsequent strategies clean and correct.
