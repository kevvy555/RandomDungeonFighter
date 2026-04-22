# Head rendering: box projection and related systems

This document summarizes how the **3D-style head** is approximated in 2D: five textures (top, front, back, left, right), **box projection** math, **foreshortening** for pose, **limb inspector** debug controls, and the **curved crop** shader for the top of the head.

---

## High-level idea

The creature still has a single **Head** body part. Which textures you see is entirely a **rendering** choice driven by animation pose:

- **Pitch** (nod): reveals **front** (positive / backward tilt) or **back** (negative / forward tilt), with the **top** texture sliding and clipping.
- **Roll** (tilt toward shoulder): reveals **left** or **right** side textures, with similar top-face behaviour.
- **Yaw** (turn in plane): rotates the **whole** composed head in 2D; it does not swap which “box” face is dominant (by design).

Pitch and roll are not combined in one extreme pose in this model; the renderer still receives both angles and `BoxProjectionRenderer` can output top + pitch face + roll face when both tilts are non-zero.

---

## Key files

| Area | File |
|------|------|
| Box math (sizes, offsets, crops) | `RandomDungeonFighter.GraphicsEngine/Rendering/Strategies/BoxProjectionRenderer.cs` |
| Drawing (textures, SpriteBatch, shader path) | `RandomDungeonFighter.GraphicsEngine/Rendering/Strategies/TextureLimbDrawStrategy.cs` |
| Head yaw / pitch / roll → layout offsets | `RandomDungeonFighter.GraphicsEngine/Rendering/Animation/Strategies/HeadForeshorteningStrategy.cs` |
| Pose → per-limb `AppliedPose` (then strategies) | `RandomDungeonFighter.GraphicsEngine/Rendering/Animation/JointPoseApplier.cs` |
| Screen placement, facing, calls draw strategy | `RandomDungeonFighter.GraphicsEngine/Rendering/CreatureLimbRenderer.cs` |
| Effect load + wiring to player/monsters | `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs`, `RandomDungeonFighter.GraphicsEngine/Rendering/MonsterRenderer.cs` |
| Curved trailing-edge clip (HLSL) | `RandomDungeonFighter.GraphicsEngine/Content/Effects/EllipseClip.fx` (content name: `Effects/EllipseClip`) |
| Content registration | `RandomDungeonFighter.GraphicsEngine/Content/Content.mgcb` |
| Box projection unit tests | `RandomDungeonFighter.GraphicsEngine.Tests/Rendering/Strategies/BoxProjectionRendererTest.cs` |
| Pose: pitch, yaw, roll on parts | `RandomDungeonFighter.CoreGameEngine/Animation/AnimationPose.cs` |
| Debug roll / pitch / rotate keys | `RandomDungeonFighter.CoreGameEngine/Input/InputAction.cs`, `DungeonKeyMap.cs` |
| Debug offsets applied to pose | `RandomDungeonFighter.GraphicsEngine/Rendering/LimbInspectorRuntimeState.cs` |
| Key handling + UI hints | `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs`, `LimbInspectorPanel.cs` |

Textures follow the existing convention plus variants, under species folders, for example:

- `Images/Creatures/{Species}/Limbs/Head` — top  
- `Images/Creatures/{Species}/Limbs/Head_Front`, `Head_Back`, `Head_Left`, `Head_Right`

---

## How `BoxProjectionRenderer` works

`BoxProjectionRenderer.Compute(pitch, roll, baseWidth, baseHeight)` returns a **`ProjectionResult`**:

1. **Angles** are clamped to ±90° (`±π/2`).

2. **Reveal strength** uses `sin(|pitch|)` and `sin(|roll|)` as “how much” of the side/front/back strip is visible (foreshortening).

3. **Top face**
   - The top quad **slides** away from the face that is growing, and its **trailing** edge is described by **`TopFaceCrop`** (fraction cropped from bottom/top and left/right in texture space).
   - **`OverlapFraction`** (0 = flush 1:1 slide with the revealed strip, 1 = no slide) tunes how much the top overlaps the growing face.

4. **Pitch face** (front or back)
   - **Height** scales with `sin(|pitch|)` (thin strip → full height at 90°).
   - **Width** uses a **ramp**: starts near **`FaceMinWidthFraction`**, eases in quadratically to full width by **`FaceFullWidthThreshold`** of the reveal fraction so the face does not start at full width.
   - **Local offset** keeps the inner edge aligned with the head boundary; **full texture** is drawn into the compressed destination (not a cropped strip), with **vertical flip** where needed so the chin meets the top edge correctly.

5. **Roll face** (left or right)
   - Same idea on the other axis: strip width from `sin(|roll|)`, height ramped like pitch, **horizontal flip** as needed.

6. **Helpers**
   - `ComputeTopSourceRect` — straight **source rectangle** crop for the top texture when not using the shader path.
   - `ComputeFaceWidthScale` — ease-in width ramp for pitch/roll faces.
   - Vertical/horizontal source helpers exist for other code paths; box-projected head draws pitch/roll faces with **full** textures into foreshortened rects.

Constants worth tuning live on **`BoxProjectionRenderer`** (e.g. `OverlapFraction`, `FaceMinWidthFraction`, `FaceFullWidthThreshold`).

---

## How drawing ties it together (`TextureLimbDrawStrategy`)

- **`BoxProjectedParts`** currently includes **`BodyPartType.Head`** only (torso could reuse the same path later).
- **`DrawBoxProjectedPart`**:
  - Calls **`BoxProjectionRenderer.Compute`** with `animPitch` / `animRoll` and on-screen pixel width/height.
  - Draw order: typically **top** (underlapping or overlapping depending on overlap tuning), then **pitch** face, then **roll** face (order matters for overlap).
  - **Top face**: if a custom **`Effect`** is set (`SetEllipseClipEffect`), the full top texture is drawn at **full** head size with **`MatrixTransform`** set to the viewport orthographic matrix (MonoGame does not set this on custom effects). The shader receives **`CropAmounts`** (top/bottom/left/right UV fractions) and **`Curvature`** for a **parabolic** trailing edge instead of a hard rectangle crop. The draw position still uses **`TopFace.LocalOffset`** so the top slides with **`OverlapFraction`**. If no effect is loaded, the code falls back to **source-rect** crop from `ComputeTopSourceRect`.
  - **Pitch / roll faces**: `SpriteBatch.Draw` with flipped axes as required; destination size comes from `FaceProjection` (including width ramp).

---

## Head pose vs box projection (`HeadForeshorteningStrategy` + `CreatureLimbRenderer`)

- **`JointPoseApplier`** produces **`AppliedPose`** per layout entry: offset, rotation, pitch, yaw, roll, back-facing flag.
- **`HeadForeshorteningStrategy.PostProcess`** adjusts the **head** and **head sub-features** (ears, eyes, nose, brain, …):
  - **Yaw**: lateral “sphere” style projection on X.
  - **Pitch**: shared **nod translation** so head, brain, and features move together; sub-features use **`featurePose.AnimOffset - headPose.AnimOffset`** as baseline to avoid a pop when pitch first leaves zero; **ears** get an extra lateral tuck with pitch.
  - **Roll**: **not** added to **`AnimRotation`** (roll is for box projection / side reveal only, not spinning the head sprite in the plane).
- **`CreatureLimbRenderer`** passes **`animPitch`**, **`animYaw`**, **`animRoll`** into **`DrawLimb`**; the head uses the box-projected branch when the part type is in **`BoxProjectedParts`**.

---

## Debug: limb inspector roll (and existing pitch/rotate)

- **`LimbInspectorRuntimeState`** stores per-part debug deltas for rotation, pitch, and roll; **`ApplyToPose`** merges them into **`AnimationPose.SetPartPose`** (including **`RollRadians`**).
- **`DungeonGameScene`** handles **`LimbInspectorRollLeft` / `LimbInspectorRollRight`** (e.g. Right Shift / Page Down per `DungeonKeyMap`).
- **`Run`** no longer uses Right Shift so it does not conflict with roll-left.

---

## Tests

- **`BoxProjectionRendererTest`**: geometry, crops, overlap-related slides, width ramp, `ComputeTopSourceRect`, etc.
- Graphics engine project exposes internals to the test assembly where needed for testing **`BoxProjectionRenderer`**.

---

## Design intent (short)

- **Yaw**: turn the composition; same “slice” of pitch/roll foreshortening, just rotated.
- **Pitch / roll**: geometric **reveal** with **compressed** side faces (full texture in a thin quad widening with tilt), **sliding/clipped** top, tunable **overlap**, optional **curved** UV crop on the top via shader, and **width ramp** so faces do not appear at full width immediately.
- **Head group motion**: foreshortening strategy keeps sub-features coherent with the head under nod and keeps **roll** out of **2D rotation** so “tilt to shoulder” reads as box tilt, not a spin.

---

*This file is a working summary of the implementation as of the conversation that produced it; constants and draw order may change in code over time.*
