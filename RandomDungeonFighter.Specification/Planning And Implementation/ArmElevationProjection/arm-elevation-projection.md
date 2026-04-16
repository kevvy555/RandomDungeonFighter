# Arm Elevation Projection Model

## Problem
In a top-down 2D game, arms hang downward toward the floor. From the camera's perspective, a downward-pointing arm should be foreshortened to near-invisible. As the arm lifts into the camera plane (swinging forward, raising to attack), parts should progressively emerge from behind the shoulder, lengthening and sliding outward.

Previous approach (per-part pitch) scaled each part's height independently but didn't handle positional collapse or child occlusion correctly.

## Model

### Elevation Angle
Each arm chain has ONE elevation angle derived from its UpperArm:

```
elevation = clamp(|totalRotation| + posePitch, 0, PI/2)
```

- `elevation = 0`: arm pointing straight at floor (invisible)
- `elevation = PI/2`: arm fully horizontal in camera plane (fully visible)

### Projection Rules

Given the shoulder attachment point (top of UpperArm rest position), and each part's distance along the chain from the shoulder:

1. **Visible height** = `partLength * sin(elevation)` (clamped to 10% minimum)
2. **Position collapse** = each part's rest offset is lerped toward the shoulder point by `(1 - sin(elevation))`
3. **Chain direction** = follows the UpperArm's rotation vector. Parts extend outward along that direction.
4. **Width** stays constant regardless of elevation.
5. **Parts overlap slightly** at low elevations, blending into each other at the shoulder.

### Animation Integration

- **Walk cycle**: arm rotation naturally produces elevation via `|totalRotation|`. No explicit pitch needed.
- **Attack swing**: positive pitch adds elevation so the arm becomes visible during windup/strike.
- **Idle**: arms remain collapsed (elevation near 0).
- **Debug stepping**: Home/End keys control pitch (= elevation modifier).

### Draw Order
At low elevation, shoulder parts (UpperArm) draw on top of child parts (they're "in front"). Current draw order constants handle this correctly since UpperArm has a higher draw priority than LowerArm etc.

## Architecture

The projection is implemented as a post-processing pass in `JointPoseApplier.Apply()`. After the normal parent-child cascade computes offsets and rotations, `PostProcessArmElevation` reprojects arm chain parts based on the UpperArm's computed elevation angle.

Arm chain parts: UpperArm, LowerArm, Hand, Finger.
