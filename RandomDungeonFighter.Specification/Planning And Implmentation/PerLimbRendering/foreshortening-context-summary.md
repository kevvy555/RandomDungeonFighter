# Foreshortening System - Context Summary for New Chat

## What This Is

This is a creature body animation system for a 2D top-down RPG (MonoGame/Nez engine). The system renders creatures with foreshortening to give the illusion of 3D depth - body parts that point toward/away from the viewer appear compressed rather than full-size.

---

## Project Architecture

Three-project solution:
- **CoreGameEngine** - engine-agnostic gameplay logic, animation data, pose definitions
- **GraphicsEngine** - MonoGame/Nez rendering, layout, pose application
- **DataAccess** - persistence only

`Core` must never reference MonoGame or Nez types.

---

## Key Files

### CoreGameEngine

**`CoreGameEngine\Animation\AnimationPose.cs`**
- `PartPose` - the pose for a single body part:
  ```csharp
  public readonly record struct PartPose(float RotationRadians, float OffsetX, float OffsetY, float PitchRadians = 0f);
  ```
- `AnimationPose` - holds a `Dictionary<(BodyPartType, int sideIndex), PartPose>`
- Has `SetPartPose(...)`, `TryGetPartPose(...)`, `BlendWith(...)` methods
- **Planned change:** Add `YawRadians` and `RollRadians` to `PartPose` (default 0, backward compat)

**`CoreGameEngine\Animation\JointConstraint.cs`**
- `JointConstraint` record with `MinRotationRadians`, `MaxRotationRadians`, `RestRotationRadians`
- `Clamp(float rotation)` method
- `HumanoidDefaults` static dictionary keyed by `BodyPartType` with default humanoid ranges:
  - Head: +/-90 deg, UpperArm: +/-180 deg, LowerArm: -6 to 149 deg, Hand: +/-60 deg
  - UpperLeg: -90 to 115 deg, LowerLeg: -135 to 6 deg, Foot: +/-40 deg, Toe: +/-30 deg
- **Planned change:** Add MinYaw/MaxYaw, MinPitch/MaxPitch, MinRoll/MaxRoll per axis

### GraphicsEngine

**`GraphicsEngine\Rendering\Animation\JointPoseApplier.cs`** ← main file
- `AppliedPose` result struct:
  ```csharp
  public readonly record struct AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false);
  ```
- `Apply(AnimationPose, IReadOnlyList<LimbLayoutEntry>, IReadOnlyDictionary<BodyPartType, JointConstraint>?)` - main entry point
  - Sorts parts root-first by hierarchy depth
  - For each part: looks up pose, accumulates parent rotation/offset, applies pivot displacement, clamps via constraint
  - After all parts: calls `PostProcessArmElevation(result, entryLookup)`
- `PostProcessArmElevation(...)` - the ONLY foreshortening specialization currently implemented (arms only):
  - Iterates all UpperArm side indexes
  - `elevation = uaPose.AnimPitch` (AnimPitch drives how raised the arm is, AnimRotation drives compass direction - these are orthogonal)
  - `projScale = sin(elevation)` - how extended the chain is
  - `foreshortPitch = PI/2 - min(elevation, PI/2)` - passed to renderer for height scaling
  - `shoulderOffset` = top of UpperArm rest position (attachment point)
  - `chainDir = (sin(rot), -cos(rot))` - direction arm extends
  - `perpDir = (cos(rot), sin(rot))` - perpendicular for lateral offsets (finger spread etc)
  - For each chain part [UpperArm, LowerArm, Hand, Finger]:
	- `yDist` = Y distance from shoulder (Y-only, not full vector)
	- `lateralOffset` = X offset from upper arm center
	- `projectedOffset = shoulderOffset + chainDir * yDist * projScale + perpDir * lateralOffset`
	- `newAnimOffset = projectedOffset - partEntry.RestOffset`
  - Shoulder cap: pitch capped at `arccos(0.8) ≈ 0.6435 rad` so shoulder never shrinks below 80% height

**`GraphicsEngine\Rendering\CreatureLimbRenderer.cs`**
- Calls `_poseApplier.Apply(externalPose, _cachedLayout, JointConstraints)`
- Final draw: `localOffset = entry.RestOffset + animOffset`, rotated by facing angle
- Pitch-based height scaling: `pixelHeight *= Math.Max(MathF.Cos(MathF.Abs(animPitch)), 0.1f)`
- 3px joint overlap based on `PivotOffset`
- Draws held items on hands before limb meshes
- **Planned change:** Will also apply yaw (width foreshortening) and roll. Will host the crossfade texture system.

**`GraphicsEngine\Rendering\Layout\CreatureBodyLayout.cs`**
- Computes rest positions, draw order, pivot offsets for all body parts
- Key methods: `LayoutArmsDownward(...)`, `LayoutLegsDownward(...)`, `LayoutFeet(...)`, `LayoutToes(...)`, `LayoutHeads(...)`, `ComputePivotOffsets(...)`
- Arms get a more complex layout (shoulder cap, spread, side-aware)
- Legs use simpler column placement

**`GraphicsEngine\Rendering\Layout\LimbHierarchyRules.cs`**
- Anatomical parent-child tree:
  - Torso (root) → Head, Shoulder, UpperArm, UpperLeg, Tail, Wing
  - UpperArm → LowerArm → Hand → Finger
  - UpperLeg → LowerLeg → Foot → Toe

---

## How Foreshortening Works (Arms - Current Reference)

```
AnimationPose
  UpperArm: RotationRadians = compass direction (which way arm points)
			PitchRadians    = elevation (0 = pointing at floor, PI/2 = horizontal, PI = pointing at ceiling)

JointPoseApplier.Apply(...)
  → base hierarchy accumulation (all parts)
  → PostProcessArmElevation(...)
	  elevation = UpperArm.AnimPitch
	  projScale = sin(elevation)          // 0 when down, 1 when horizontal
	  foreshortPitch = PI/2 - elevation   // 0 when horizontal (full height), PI/2 when down (invisible)
	  chainDir = rotated downward vector  // direction arm extends
	  perpDir  = rotated sideward vector  // preserves lateral spread

	  for each part in [UpperArm, LowerArm, Hand, Finger]:
		  projected = shoulder + chainDir * yDist * projScale + perpDir * lateralOffset
		  animOffset = projected - restOffset

CreatureLimbRenderer.Draw(...)
  pixelHeight *= cos(animPitch)           // height scaling from foreshortening
```

**At rest (elevation = 0):** arm points straight down, fully collapsed behind torso, invisible.
**Arm horizontal (elevation = PI/2):** arm at full extension, full height, no compression.

---

## What Is Planned (Not Yet Implemented)

### Immediate - Data Model Extension
- `PartPose` gains `YawRadians` (left/right turn) and `RollRadians` (side tilt), both default 0
- `JointConstraint` gains per-axis limits (MinYaw/MaxYaw, MinPitch/MaxPitch, MinRoll/MaxRoll)

### Strategy Pattern
- Replace hardcoded `PostProcessArmElevation` call with `List<IForeshorteningStrategy>`
- `IForeshorteningStrategy` interface: `bool CanHandle(BodyPartType)`, `void PostProcess(...)`
- `ArmForeshorteningStrategy` = extracted `PostProcessArmElevation`, no logic changes
- Strategies configured per species via a `BodyPlan` concept

### New Strategies To Build
| Strategy | Limb Chain | Key Difference From Arms |
|---|---|---|
| `LegForeshorteningStrategy` | UpperLeg → LowerLeg → Foot → Toe | Hip anchor instead of shoulder; torso covers legs at rest (same pattern as shoulder covers arms) |
| `TorsoForeshorteningStrategy` | Torso | Yaw shifts shoulder+hip anchors; pitch bends body; roll tilts shoulder line |
| `HeadForeshorteningStrategy` | Head + sub-features | Full curved surface projection for facial features (eyes, ears, nose) as head turns/nods |
| `WingForeshorteningStrategy` | Wing | Similar to arm elevation model |
| `TailForeshorteningStrategy` | Tail | Multi-segment chain projection |

### Crossfade Texture System
- Convention-based texture naming (_front, _back)
- Both textures drawn with alpha blend, fade starts ~60 deg, completes ~90 deg
- Applied to torso (bend forward shows back) and head (nod shows back of head)

### Constraint Values (Planned Defaults)
| Part | Yaw | Pitch | Roll |
|---|---|---|---|
| Torso | +/-45 deg | existing | +/-30 deg |
| Head | +/-90 deg | +/-45 deg | +/-30 deg |

---

## Terminology

| Term | Meaning |
|---|---|
| **Yaw** | Left/right turn (head look, torso twist) |
| **Pitch** | Forward/back tilt / elevation (arm raise, leg kick, body bend) |
| **Roll** | Side lean (head tilt, body lean) |
| **Rotation** | Compass-plane spin (arm/leg swing direction in the flat 2D plane) |
| **AnimPitch** | The pitch value stored in `AppliedPose`, read by renderer for height scaling |
| **projScale** | `sin(elevation)` - how extended a chain is (0 = collapsed, 1 = full extension) |
| **chainDir** | Unit vector in the direction the limb chain extends |
| **perpDir** | Unit vector perpendicular to chain, used to preserve lateral spread |
| **SideIndex** | 0 = left side of body, 1 = right side. Multi-instance parts (toes, fingers) use higher indexes |
| **BodyPlan** | Per-species configuration of which foreshortening strategies apply |

---

## Phase Plan (Summary)

| Phase | Goal | Status |
|---|---|---|
| 0 | Fix arm foreshortening bugs (done by owner) | IN PROGRESS |
| 1 | Add Yaw/Roll to PartPose | NOT STARTED |
| 2 | Add per-axis joint constraints | NOT STARTED |
| 3 | Extract IForeshorteningStrategy pattern | NOT STARTED |
| 4 | LegForeshorteningStrategy | NOT STARTED |
| 5 | TorsoForeshorteningStrategy | NOT STARTED |
| 6 | Crossfade texture system | NOT STARTED |
| 7 | HeadForeshorteningStrategy | NOT STARTED |
| 8 | Wing/tail strategies | NOT STARTED |
| 9 | Non-humanoid body plans | NOT STARTED |

Full detailed plan: `RandomDungeonFighter.Specification\Planning And Implmentation\PerLimbRendering\implementation-plan-whole-body-foreshortening.md`
Full analysis: `RandomDungeonFighter.Specification\Planning And Implmentation\PerLimbRendering\analysis-whole-body-foreshortening.md`
