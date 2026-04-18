# Foreshortening System - Context Summary

## What This Is

A creature body animation system for a 2D top-down RPG (MonoGame/Nez engine). The system renders creatures with foreshortening to give the illusion of 3D depth — body parts that point toward or away from the viewer appear compressed rather than full-size.

---

## Project Architecture

Three-project solution:
- **CoreGameEngine** — engine-agnostic gameplay logic, animation data, pose definitions
- **GraphicsEngine** — MonoGame/Nez rendering, layout, pose application
- **DataAccess** — persistence only

`CoreGameEngine` must never reference MonoGame or Nez types.

---

## Key Files

### CoreGameEngine

**`CoreGameEngine\Animation\AnimationPose.cs`**
- `PartPose` — the pose for a single body part:
  ```csharp
  public readonly record struct PartPose(
      float RotationRadians,
      float OffsetX, float OffsetY,
      float PitchRadians = 0f,
      float YawRadians   = 0f,
      float RollRadians  = 0f);
  ```
- `AnimationPose` — holds a `Dictionary<(BodyPartType, int sideIndex), PartPose>`
- Methods: `SetPartPose(...)`, `TryGetPartPose(...)`, `BlendWith(...)`

**`CoreGameEngine\Animation\JointConstraint.cs`**
- `JointConstraint` record with `MinRotationRadians`, `MaxRotationRadians`, `RestRotationRadians`
  and per-axis limits: `MinYaw/MaxYaw`, `MinPitch/MaxPitch`, `MinRoll/MaxRoll`
- `Clamp(float)`, `ClampYaw(float)`, `ClampPitch(float)`, `ClampRoll(float)` methods
- `HumanoidDefaults` static dictionary keyed by `BodyPartType`:
  - **LowerArm** — locked, Min = Max = 0 (no independent rotation; arm chain drives it)
  - **Finger** — locked, Min = Max = 0 (no independent rotation; hand drives it)
  - **Hand** — ball socket, +/-60 deg
  - **UpperArm** — +/-180 deg
  - **Head** — +/-90 deg
  - **UpperLeg / LowerLeg / Foot / Toe** — anatomical hinge/ball-socket ranges

### GraphicsEngine

**`GraphicsEngine\Rendering\Animation\JointPoseApplier.cs`**
- `AppliedPose` result struct:
  ```csharp
  public readonly record struct AppliedPose(
	  Vector2 AnimOffset, float AnimRotation, float AnimPitch,
	  bool IsBackFacing = false, float AnimYaw = 0f, float AnimRoll = 0f);
  ```
- `Apply(AnimationPose, IReadOnlyList<LimbLayoutEntry>, IReadOnlyDictionary<BodyPartType, JointConstraint>?)`:
  1. Sorts parts root-first by hierarchy depth
  2. For each part: looks up pose, accumulates parent rotation/offset, applies pivot displacement
  3. Clamps local rotation via JointConstraint (local only — parent motion is never blocked)
  4. After all parts: runs all registered `IForeshorteningStrategy` instances via `PostProcess`
- Takes a `BodyPlan` enum (Humanoid, Quadruped, Spider) and gets the appropriate strategy list from `ForeshorteningStrategyFactory`

**`GraphicsEngine\Rendering\Animation\Strategies\IForeshorteningStrategy.cs`**
- Interface: `void PostProcess(Dictionary<(BodyPartType, int), AppliedPose> result, Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)`
- Strategies run after the full hierarchy has been resolved; they reproject part positions based on elevation/angle

**`GraphicsEngine\Rendering\Animation\Strategies\ForeshorteningStrategyFactory.cs`**
- Maps `BodyPlan` to an ordered list of strategies:
  - **Humanoid** — `TorsoForeshorteningStrategy`, `HeadForeshorteningStrategy`, `ArmForeshorteningStrategy`, `LegForeshorteningStrategy`, `WingForeshorteningStrategy`, `TailForeshorteningStrategy`
  - **Quadruped** — `TorsoForeshorteningStrategy`, `HeadForeshorteningStrategy`, `QuadrupedLegForeshorteningStrategy`, `TailForeshorteningStrategy`
  - **Spider** — `TorsoForeshorteningStrategy`, `HeadForeshorteningStrategy`, `SpiderLegForeshorteningStrategy`

**`GraphicsEngine\Rendering\CreatureLimbRenderer.cs`**
- Calls `_poseApplier.Apply(externalPose, _cachedLayout, JointConstraints)`
- Final draw: `localOffset = entry.RestOffset + animOffset`, rotated by creature facing
- Pitch-based height scaling: `pixelHeight *= max(cos(|animPitch|), 0.1f)`
- Yaw-based width scaling: `pixelWidth *= max(cos(|animYaw|), 0.1f)`
- Uses `TextureLimbDrawStrategy` (full-graphics) or `DebugLimbDrawStrategy` (debug mode)

**`GraphicsEngine\Rendering\Strategies\TextureLimbDrawStrategy.cs`**
- Resolves front and `_Back` textures per species/part type
- Crossfades between front and back textures based on `IsBackFacing` and angle
- `_Back` textures follow the naming convention `{PartType}_Back.png`
- All `_Back` textures are registered in `Content.mgcb`

**`GraphicsEngine\Rendering\Layout\CreatureBodyLayout.cs`**
- Computes rest positions, draw order, pivot offsets for all body parts
- Arms: shoulder cap, side-aware inboard/outboard placement, finger distribution across hand width
- Legs: column placement overlapping torso centre
- Hierarchy: Torso (root) -> Head, Shoulder, UpperArm, UpperLeg, Tail, Wing -> LowerArm -> Hand -> Finger / LowerLeg -> Foot -> Toe

**`GraphicsEngine\Rendering\Layout\LimbHierarchyRules.cs`**
- Defines the anatomical parent-child tree used by `JointPoseApplier` for hierarchy sort and pivot accumulation

---

## Implemented Strategies

### ArmForeshorteningStrategy
Handles the full arm chain: UpperArm -> LowerArm -> Hand -> Finger.

**Elevation model:**
- `elevation = UpperArm.AnimPitch` — how raised the arm is
- `projScale = |sin(elevation)|` — 0 when collapsed, 1 when horizontal
- `foreshortPitch = |PI/2 - |elevation||` — passed to renderer for height scaling
- `depthSign` — negative elevation means arm is behind the body
- `isBackFacing` — true when arm extends behind the torso

**Chain projection (UpperArm, LowerArm, Hand):**
- `shoulderOffset` = top of UpperArm rest position (attachment point to torso)
- `chainDir = (sin(rot), -cos(rot))` — direction arm extends
- `perpDir  = (cos(rot),  sin(rot))` — perpendicular for lateral offsets
- For each part: `projected = shoulderOffset + chainDir * yDist * projScale + perpDir * lateralOffset`
  - `yDist` = actual Y distance from shoulderOffset in rest layout (not NormHeight — matches proven leg strategy pattern)
  - `lateralOffset` = X distance from UpperArm centre in rest layout

**Finger projection:**
- Same formula, but `lateralOffset` is measured from the hand centre so fingers fan correctly across the hand
- Fingers share the hand's accumulated world rotation — they cannot rotate independently

**Shoulder cap:**
- Stays at rest position; pitch capped at arccos(0.8) ~0.6435 rad so it never shrinks below 80% height

### LegForeshorteningStrategy
Handles UpperLeg -> LowerLeg -> Foot -> Toe. Identical algorithm to the arm strategy with the hip as anchor instead of shoulder. Torso draw-order covers leg roots at rest (no explicit hip cap needed).

### TorsoForeshorteningStrategy
Handles the torso with yaw, pitch, and roll foreshortening. Shifts shoulder and hip anchor points as the body twists/bends. Drives `IsBackFacing` for torso texture crossfade.

### HeadForeshorteningStrategy
Handles the head and all facial sub-features (eyes, ears, nose, antenna, mandible). Uses spherical surface projection to reposition features as the head yaws and pitches. Drives `IsBackFacing` for head texture crossfade.

### WingForeshorteningStrategy
Handles wings using the same elevation model as arms.

### TailForeshorteningStrategy
Handles multi-segment tail chains.

### QuadrupedLegForeshorteningStrategy
Handles quadruped leg chains with quadruped-specific anchor positioning.

### SpiderLegForeshorteningStrategy
Handles spider/arthropod leg chains with radial placement and per-leg projection axes.

---

## How Foreshortening Works (Arm Example)

```
AnimationPose
  UpperArm: RotationRadians = compass direction (which way arm points in the XY plane)
			PitchRadians    = elevation (0 = pointing at floor, PI/2 = horizontal, PI = ceiling)

JointPoseApplier.Apply(...)
  -> base hierarchy accumulation (all parts, roots first)
  -> ArmForeshorteningStrategy.PostProcess(...)
	   elevation      = UpperArm.AnimPitch
	   projScale      = |sin(elevation)|       // 0 collapsed, 1 horizontal
	   foreshortPitch = |PI/2 - |elev||        // 0 horizontal (full height), PI/2 collapsed (invisible)
	   shoulderOffset = UpperArm.RestOffset - (0, NormSize.Y * 0.5)
	   chainDir       = (sin(rot), -cos(rot))
	   perpDir        = (cos(rot),  sin(rot))

	   for each part [UpperArm, LowerArm, Hand]:
		   projected  = shoulderOffset + chainDir * yDist * projScale + perpDir * lateralOffset
		   animOffset = projected - restOffset

	   for each Finger:
		   same formula, lateralOffset measured from hand centre

CreatureLimbRenderer.Draw(...)
  pixelHeight *= cos(animPitch)   // height compression from elevation
  pixelWidth  *= cos(animYaw)     // width compression from yaw
```

At rest (elevation = 0): arm points at floor, fully collapsed, hidden behind torso.
Arm horizontal (elevation = PI/2): full extension, full height, no compression.
Arm behind body (elevation < 0): chain projects in reverse depth, IsBackFacing = true.

---

## Terminology

| Term | Meaning |
|---|---|
| **Yaw** | Left/right turn (head look, torso twist) |
| **Pitch** | Forward/back tilt / elevation (arm raise, leg kick, body bend) |
| **Roll** | Side lean (head tilt, body lean) |
| **Rotation** | Compass-plane spin in the flat 2D plane (arm/leg swing direction) |
| **AnimPitch** | The pitch value in `AppliedPose`; read by renderer for height scaling |
| **projScale** | `|sin(elevation)|` — how extended a chain is (0 = collapsed, 1 = full extension) |
| **chainDir** | Unit vector in the direction the limb chain extends |
| **perpDir** | Unit vector perpendicular to chain; preserves lateral spread |
| **SideIndex** | 0 = left, 1 = right. Multi-instance parts (fingers, toes) use higher indexes; even = left, odd = right |
| **BodyPlan** | Per-species enum (Humanoid, Quadruped, Spider) that selects the strategy list |
| **IsBackFacing** | Flag on `AppliedPose`; triggers back-texture crossfade in `TextureLimbDrawStrategy` |
