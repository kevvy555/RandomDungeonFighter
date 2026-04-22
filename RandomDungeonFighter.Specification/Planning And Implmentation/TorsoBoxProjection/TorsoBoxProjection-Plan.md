# Torso Box Projection - Implementation Plan

## Goal

Extend the head's box projection rendering system to the torso. When the torso pitches
or rolls, front/back/left/right face textures reveal geometrically (identical mechanism
to the head). Yaw rotates the composed torso in-plane without changing which face is
dominant.

---

## Architecture Context

### How the head system works (reference)
- `BoxProjectionRenderer.Compute(pitch, roll, width, height)` returns a `ProjectionResult`
  with up to 3 simultaneous faces: top, pitch face (front/back), roll face (left/right).
- `TextureLimbDrawStrategy.DrawBoxProjectedPart()` calls `Compute()` and issues up to 3
  `SpriteBatch.Draw()` calls.
- Parts listed in `BoxProjectedParts` are automatically routed to this path.
- The `EllipseClip.fx` shader rounds the top-face trailing edge for the head's silhouette.

### How torso child propagation works
- `JointPoseApplier` does NOT cascade pitch/yaw/roll from parent to child — each part
  stores independent orientation values.
- `TorsoForeshorteningStrategy` does cascade **position shifts** (dy/dx) to Shoulder,
  UpperArm, Head, UpperLeg, Wing, Tail based on the torso's yaw/pitch/roll angles.
- This means: torso box projection affects ONLY the torso's visual rendering. Child
  parts automatically follow position without inheriting torso rotation.

---

## Decisions

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Top-face shape | Straight-line crop (no shader) | Torso is rectangular; round silhouette shader is head-only |
| Yaw behaviour | In-plane rotation only (same as head) | Consistent with head design |
| Species scope | Human + Orc | Orc_Spider has no side textures |
| Torso_Back | Reused as pitch-face back reveal | Already loaded into `_backTextureCache` |
| Overlap constants | Start with head defaults (OverlapFraction=0.75) | Tune later if needed |

---

## Files Changed

| File | Change |
|------|--------|
| `RandomDungeonFighter.GraphicsEngine/Rendering/Strategies/TextureLimbDrawStrategy.cs` | Add `BodyPartType.Torso` to `BoxProjectedParts`; make EllipseClip shader conditional on Head only |
| `RandomDungeonFighter.GraphicsEngine/Rendering/CreatureLimbRenderer.cs` | Exclude `BodyPartType.Torso` from generic `cos(pitch)` height scaling (box projection handles it internally) |
| `RandomDungeonFighter.GraphicsEngine/Content/Content.mgcb` | Register `Torso_Front.png`, `Torso_Left.png`, `Torso_Right.png` for Human and Orc |
| `Human/Limbs/TorsoSide_Left.png` | Renamed to `Torso_Left.png` |
| `Human/Limbs/TorsoSide_Right.png` | Renamed to `Torso_Right.png` |
| `Orc/Limbs/TorsoSide_Left.png` | Renamed to `Torso_Left.png` |
| `Orc/Limbs/TorsoSide_Right.png` | Renamed to `Torso_Right.png` |

---

## Files NOT Changed (scope boundaries)

- `BoxProjectionRenderer.cs` - already generic, works for any body part
- `TorsoForeshorteningStrategy.cs` - position cascading already correct
- `HeadForeshorteningStrategy.cs` - head-only, unaffected
- `JointPoseApplier.cs` - pitch/yaw/roll pass-through already works
- `AnimationPose.cs` - independent per-part poses already supported
- Arm/Leg/Wing/Tail strategies - position cascading via TorsoForeshorteningStrategy

---

## Assets Required

| Asset | Status |
|-------|--------|
| `Human/Limbs/Torso_Left.png` | Done (renamed from TorsoSide_Left) |
| `Human/Limbs/Torso_Right.png` | Done (renamed from TorsoSide_Right) |
| `Human/Limbs/Torso_Front.png` | **Needs creating by artist** |
| `Orc/Limbs/Torso_Left.png` | Done (renamed from TorsoSide_Left) |
| `Orc/Limbs/Torso_Right.png` | Done (renamed from TorsoSide_Right) |
| `Orc/Limbs/Torso_Front.png` | **Needs creating by artist** |

---

## Implementation Progress

- [x] Rename TorsoSide_Left/Right to Torso_Left/Right for Human and Orc
- [x] Register Torso_Front/Left/Right in Content.mgcb
- [x] Add `BodyPartType.Torso` to `BoxProjectedParts` in TextureLimbDrawStrategy
- [x] Restrict EllipseClip shader to Head only in `DrawBoxProjectedPart`
- [x] Exclude Torso from generic pitch height scaling in CreatureLimbRenderer
- [ ] Artist creates Torso_Front.png for Human and Orc
- [ ] Visual test via Limb Inspector (select Torso, adjust pitch/roll)
- [ ] Verify child parts follow torso position correctly
- [ ] Build passes, existing BoxProjectionRendererTest passes

---

## Testing Notes

### Limb Inspector validation
1. Select Torso in the debug limb inspector panel
2. Apply pitch (forward/backward bend): front or back face should reveal as a growing strip
3. Apply roll (lean sideways): left or right face should reveal as a growing strip
4. Apply yaw (twist): torso composition should rotate in-plane, no face swap
5. Confirm head, shoulders, arms, legs shift position to follow the torso

### Edge cases
- Combined pitch + roll: top + pitch face + roll face visible simultaneously
- Extreme angles (+-90 degrees): faces should fully reveal, top slides away
- Missing Torso_Front texture: system falls back to debug shapes gracefully
