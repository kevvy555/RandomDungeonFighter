# Pitch / Foreshortening System Design

## Problem
The current animation system only supports 2D rotation and XY offset per body part. When a creature walks, arms swing forward/backward but all segments remain fully visible at their rest length. In reality, a limb swinging toward/away from the camera should appear shorter (foreshortened). The same applies to legs, weapons, and all articulated segments.

## Concept: Per-Segment Pitch
**Pitch** = rotation around an axis perpendicular to the screen plane (tilting toward or away from the viewer).

- `PitchRadians = 0` means the segment is flat on screen (full length visible)
- `PitchRadians = PI/2` means the segment points directly at/away from the camera (zero visible length)
- Intermediate values scale the visible length by `cos(pitch)`

Each segment gets its **own** pitch value because joints bend independently:
- **Upper arm** rotates at the shoulder
- **Lower arm** rotates at the elbow (independent of upper arm pitch)
- **Hand** rotates at the wrist
- **Fingers** rotate at the knuckles
- Same hierarchy for legs: **UpperLeg** (hip), **LowerLeg** (knee), **Foot** (ankle), **Toe**

## Architecture Decision: Pitch Lives in the Pose Model (Core)

Pitch is **not** a renderer-only trick. It must:
1. Be keyframeable in animation clips (walk pitch curves differ from swing pitch curves)
2. Interpolate between keyframes like rotation and offset
3. Blend across animation layers (idle + walk + swing)
4. Accumulate through the parent-child hierarchy (optional: each segment has its own, not inherited)

Therefore pitch is added to:
- `AnimationKeyframe.PitchRadians` (Core)
- `PartPose.PitchRadians` (Core)
- All pipeline methods that pass/blend/resolve poses

The **renderer** then uses the final per-part pitch to scale visible height: `visibleHeight = height * cos(pitch)`.

## Pitch Inheritance Model
**Each segment has independent pitch.** Pitch does NOT cascade from parent to child automatically. This differs from rotation (which accumulates). Rationale:
- When you swing your upper arm forward, your elbow can be at a different angle
- The lower arm's pitch is its own joint property, not derived from the upper arm
- This gives clip factories full artistic control per joint

However, **position displacement** from parent pitch DOES cascade: if a parent is foreshortened, the child's attachment point shifts. The `JointPoseApplier` handles this by adjusting the pivot displacement calculation.

## Rendering Effect
In `CreatureLimbRenderer.DrawWithPose`:
```
float pitchScale = MathF.Cos(MathF.Abs(appliedPitch));
float visibleHeight = pixelHeight * Math.Max(pitchScale, 0.1f); // clamp to avoid zero-size
```
The width stays unchanged (the limb doesn't get thinner, just shorter in the swing direction).

## Walk Cycle Pitch Curves (Arms)
During walking, arms swing forward and back. The pitch follows a sine curve offset from the rotation:
- **UpperArm**: moderate pitch (shoulder swing ~20-30 deg)
- **LowerArm**: slightly more pitch (elbow bends more as arm swings back)
- **Hand/Finger**: subtle pitch following the hand angle

## Walk Cycle Pitch Curves (Legs)
Same principle but typically smaller amplitude since legs are viewed from above in a top-down game:
- **UpperLeg**: subtle pitch forward/back
- **LowerLeg**: knee bend creates additional pitch
- **Foot/Toe**: minimal pitch

## Weapon Swing Pitch
During an overhead chop or thrust:
- Wind-up: arm pitch increases (arm goes up/behind = toward camera)
- Strike: arm pitch decreases rapidly (arm comes forward = away from camera)
- Weapon inherits the hand's pitch for foreshortening

## Idle Pitch
Very subtle micro-pitch (breathing causes slight forward/back lean of hanging arms).

## Files Changed

### Core (engine-agnostic)
1. `AnimationKeyframe.cs` - add `PitchRadians` property
2. `AnimationPose.cs` / `PartPose` - add `PitchRadians` to the record struct and all methods
3. `AnimationTrack.cs` - interpolate `PitchRadians` in `Evaluate()`
4. `AnimationClip.cs` - pass pitch through `SamplePose()`
5. `AnimationResolver.cs` - include pitch in `FilterPoseByMask()`, `AddPoses()`, `Blend()`

### GraphicsEngine
6. `JointPoseApplier.cs` - add `AnimPitch` to `AppliedPose`, compute pivot displacement from pitch
7. `CreatureLimbRenderer.cs` - apply `cos(pitch)` foreshortening to visible height
8. `WalkClipFactory.cs` - add pitch keyframes for arms and legs
9. `IdleClipFactory.cs` - add subtle pitch keyframes for arms
10. `SwingClipFactory.cs` - add pitch keyframes for overhead chop motion
