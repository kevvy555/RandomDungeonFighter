# Arm Pose & Animation Fix

## Problem Summary

Arms currently begin from a forward-facing pose (extending along -Y in top-down view) instead of hanging naturally at the creature's sides. This causes:

1. **Idle** — arms stick straight out in front like a zombie
2. **Walk** — arm rotation produces a left-to-right lateral sweep instead of forward/back sway
3. **Attack** — weapon swings read as side-to-side slashes instead of raised wind-up into forward/downward strike

## Root Cause

The issue is primarily in the **layout layer**, not the animation curves.

`CreatureBodyLayout.LayoutArmSide()` positions the arm chain extending forward (-Y) from the torso side edges. The animation system applies rotation around the shoulder pivot, so with a forward-facing base pose, rotation swings the arms laterally across the body.

Fixing the rest pose to hang arms downward (+Y, alongside the torso) will automatically redirect rotation-based animation into the correct forward/back plane.

## Design Decisions

| Question | Decision |
|---|---|
| Hand/weapon at idle | Slight "ready" rotation so weapon angles forward, not straight down |
| Arm draw order | Behind the torso (further from camera in top-down) |
| Multi-arm stagger | Vertically along the shoulder line |
| Attack style | (B) Overhead chop: raise up first, then swing down/forward (two-axis) |
| Idle animation | Subtle pendulum sway at the sides |

## Changes Required

### 1. `CreatureBodyLayout.LayoutArmSide()` — Rest Pose Fix
- Flip arm chain from extending forward (-Y) to extending downward (+Y alongside torso)
- Shoulder attachment stays at torso side edge
- Hands and fingers follow the chain downward
- Add a small "ready" rotation offset so held weapons angle slightly forward at rest
- Set draw order so arms render behind the torso
- Multi-arm stagger: extra arms on the same side offset vertically along the shoulder line

### 2. `WalkClipFactory` — Minimal Tuning
- With corrected rest pose, existing rotation swing should now read as forward/back sway
- Verify amplitude feels natural; adjust `ArmSwingRad` and `ArmStride` if needed
- No structural change expected

### 3. `SwingClipFactory` — Two-Axis Attack Arc
- Current approach: single-axis rotation (windup at -halfArc, strike at +halfArc)
- New approach: two-phase overhead chop
  - Phase 1 (windup): raise arm upward via negative OffsetY (arm moves up in screen space) + slight backward rotation
  - Phase 2 (strike): swing arm forward/downward via positive OffsetY + forward rotation toward enemy
  - Phase 3 (follow-through): slight overshoot then return toward rest
- Finger curl during windup and open at strike can remain as-is

### 4. `IdleClipFactory` — Add Arm Sway
- Add a subtle pendulum swing track for arms at idle
- Very low amplitude, slow period
- Hands/fingers follow with dampened motion

### 5. `JointPoseApplier` — Verification Only
- Confirm pivot points work correctly with the new downward orientation
- No structural change expected

## Files Affected

| File | Change Type |
|---|---|
| `GraphicsEngine\Rendering\Layout\CreatureBodyLayout.cs` | Modify — arm rest pose, draw order, stagger |
| `GraphicsEngine\Rendering\Animation\ClipFactories\WalkClipFactory.cs` | Modify — amplitude tuning if needed |
| `GraphicsEngine\Rendering\Animation\ClipFactories\SwingClipFactory.cs` | Modify — two-axis overhead chop |
| `GraphicsEngine\Rendering\Animation\ClipFactories\IdleClipFactory.cs` | Modify — add arm sway tracks |
| `GraphicsEngine\Rendering\Animation\JointPoseApplier.cs` | Verify — no change expected |

## Risk

- Draw order change (arms behind torso) may look odd if arm width is large relative to torso — may need tuning
- Two-axis attack animation is more complex than current single-rotation approach; will need visual testing
- Creatures with unusual arm counts or body proportions may need special handling
