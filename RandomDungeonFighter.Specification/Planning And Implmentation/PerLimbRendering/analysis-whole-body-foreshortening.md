# Whole-Body Foreshortening Analysis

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

### 3.3 New Pose Degrees of Freedom Needed

The current `PartPose` has four fields: `RotationRadians`, `OffsetX`, `OffsetY`, `PitchRadians`.

For full-body motion, consider whether a **Yaw** component is needed:

| DoF | Current Use | Needed For |
|---|---|---|
| Rotation | Compass-plane spin | Arm/leg swing direction, head turn |
| Pitch | Elevation / foreshortening height | Arm raise, leg lift, body bend forward/backward |
| **Yaw** (missing) | N/A | Torso twist, head turn (distinct from rotation), side lean |

Alternatively, "Yaw" for the torso/head could be encoded as their `RotationRadians` with the foreshortening strategy interpreting it as a twist rather than a compass spin. This avoids adding a fifth field but requires each strategy to know the semantic meaning of rotation for its body region.

### 3.4 Front/Back Texture Problem

Several regions (head, torso) need to show a different visual when viewed from behind. Options:

1. **Texture swap at pitch threshold** - When pitch crosses +/-90 degrees, swap to a back-facing texture. Simple but has a hard transition.
2. **Layered front/back with opacity crossfade** - Draw both front and back textures, fading between them as pitch approaches 90 degrees. Smoother but more draw calls.
3. **Feature hiding** - For the head, simply hide face features (eyes, nose) when pitch > 90 degrees and show a "back of head" overlay. More granular control.

This is a rendering-level concern and would likely live in the draw strategies (`ILimbDrawStrategy`) rather than in the foreshortening post-process.

### 3.5 Joint Constraints vs. Full Range of Movement

Current `JointConstraint.HumanoidDefaults` restrict motion:

| Part | Current Range | Full-Range Goal |
|---|---|---|
| Head | +/-90 deg | Needs full turn (-180 to +180) for looking behind? Or is +/-90 sufficient with torso twist providing the rest? |
| UpperArm | +/-180 deg | Already full range |
| LowerArm | -6 to 149 deg | Anatomically correct; full extension to full bend |
| UpperLeg | -90 to 115 deg | May need widening for high kicks, splits |
| LowerLeg | -135 to 6 deg | Backward bend only (correct for knees) |
| Foot | +/-40 deg | May need more for pointed-toe poses |

**Key question:** Should constraints be loosened for artistic freedom, or should full range of motion come from combining constrained joints (e.g., 90 deg head turn + 90 deg torso twist = 180 deg look-behind)?

---

## 4. Implementation Priority Recommendation

| Priority | Region | Rationale |
|---|---|---|
| **1** | Extract strategy pattern | Refactor `PostProcessArmElevation` into `ArmForeshorteningStrategy` and establish the `IForeshorteningStrategy` pipeline. All subsequent work depends on this. |
| **2** | Leg foreshortening | Most directly analogous to the existing arm implementation. Can be built by mirroring the arm strategy with hip anchors. |
| **3** | Torso bend/twist | Foundational for head and shoulder behaviour. Torso pitch/twist shifts anchor points that head and arms project from. |
| **4** | Head turn/nod | Depends on torso twist being in place (head turn compounds with torso). Most visually complex due to feature repositioning. |
| **5** | Front/back texture system | Needed once torso and head can pitch past 90 degrees. Cross-cutting concern across draw strategies. |
| **6** | Wing/tail foreshortening | Lower priority, simpler chain models. |
| **7** | Non-humanoid limb strategies | Spider legs, quadruped legs, etc. Built as new strategy implementations once the pattern is proven. |

---

## 5. Open Questions

1. **Torso twist semantics:** Should torso twist be encoded as `RotationRadians` on the Torso `PartPose`, or do we need a new `YawRadians` field? Using rotation means the foreshortening strategy must distinguish "compass facing" from "body twist" for the torso specifically.

2. **Head turn vs. head rotation:** Same question - is head turn (looking left/right) a rotation or a yaw? If rotation, the head foreshortening strategy interprets rotation as a turn and foreshortens width. If yaw, we need a new pose field.

3. **Front/back visuals:** What is the preferred approach for back-of-head and back-of-torso rendering? Texture swap, crossfade, or feature hiding? Does the texture system already support alternate views per body part?

4. **Constraint philosophy:** Should "full range of movement" mean relaxing joint constraints, or combining constrained joints to achieve the full range (e.g., head turn + torso twist)? The latter is more realistic but means animations must coordinate multiple parts.

5. **Leg rest position:** Currently legs overlap the torso at rest (top-down view, standing). When leg foreshortening is added, should the "neutral" elevation represent legs pointing straight down (foreshortened to invisible, like arms at rest pointing down)? Or should standing be the neutral pose with foreshortening only applying when legs deviate from vertical?

6. **Per-creature strategy selection:** When non-humanoid creatures are introduced (spider, dog), how is the correct set of foreshortening strategies selected? Per-species configuration? Auto-detected from body part types present? A "body plan" enum?

7. **Shoulder/hip anchor shift:** When the torso twists, how far should shoulder and hip anchors shift? Is this a fixed geometric projection or should it be configurable per creature size/proportions?

8. **Animation authoring impact:** Adding foreshortening to all body regions means every animation definition needs pitch values for every part. Is there a sensible default (pitch=0 = current behaviour) so existing animations continue to work unchanged?

---

## 6. Summary

The arm foreshortening system is a solid proof-of-concept that demonstrates the core technique: chain-aware position collapse, directional projection, lateral spread preservation, and pitch-driven height scaling. The challenge is generalising this to the rest of the body while keeping the architecture extensible for future non-humanoid limb types.

The biggest structural gap is that foreshortening logic is currently hardcoded for arms only. Extracting a strategy pattern is the prerequisite for all other work. After that, legs are the easiest win (direct mirror of arms), followed by torso (foundational for everything above it), then head (most complex due to feature repositioning).

The front/back texture problem and the yaw degree-of-freedom question are cross-cutting decisions that should be resolved before deep implementation begins, as they affect the pose data model, the rendering pipeline, and the texture asset pipeline.
