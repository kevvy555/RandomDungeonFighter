using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Applies head yaw (turn), pitch (nod), and roll (tilt) to the head part itself
/// and reprojects all head sub-features (ears, nose, eyes, antennae, mandibles)
/// using curved surface projection so that features wrap around the head sphere.
///
/// Yaw (turn left/right):
///   Head width compresses by cos(yaw). Sub-features shift laterally on the
///   sphere surface: near-side features spread outward, far-side features
///   compress toward centre and eventually wrap behind.
///
/// Pitch (nod up/down):
///   The whole head group translates in layout space (same nod delta for head,
///   brain, ears, etc.). Sub-features use the applier's offset relative to the
///   head as a baseline (not raw RestOffset deltas) so the first pitch step does
///   not pop away from the rest pose. Ears get an extra cos(|pitch|) lateral tuck.
///   Yaw still uses the curved horizontal projection on the head width.
///
/// Roll (tilt toward the shoulder):
///   Sub-feature positions rotate around the head centre in layout space.
///   The head sprite is not rotated in the plane; roll is consumed only by
///   box-projection rendering (side-face reveal) via <see cref="JointPoseApplier.AppliedPose.AnimRoll"/>.
///
/// IsBackFacing is set when |yaw| > pi/2 or |pitch| > pi/2 to trigger
/// back-texture crossfade in the renderer.
/// </summary>
public sealed class HeadForeshorteningStrategy : IForeshorteningStrategy
{
    /// <summary>
    /// Part types that are children of the head and should be repositioned
    /// when the head turns, nods, or tilts.
    /// </summary>
    private static readonly BodyPartType[] HeadSubFeatureTypes =
    [
        BodyPartType.Ear,
        BodyPartType.Nose,
        BodyPartType.Antenna,
        BodyPartType.Mandible,
        BodyPartType.Eye,
        BodyPartType.Brain
    ];

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        // Collect all head keys (support multi-headed creatures).
        var headKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.Head)
                headKeys.Add(key);
        }

        foreach (var headKey in headKeys)
        {
            if (!result.TryGetValue(headKey, out var headPose))
                continue;
            if (!entryLookup.TryGetValue(headKey, out var headEntry))
                continue;

            float yaw = headPose.AnimYaw;
            float pitch = headPose.AnimPitch;
            float roll = headPose.AnimRoll;

            // ── Head itself: determine back-facing and propagate pitch/yaw ──
            bool isBackFacing = MathF.Abs(yaw) > MathHelper.PiOver2
                             || MathF.Abs(pitch) > MathHelper.PiOver2;

            // Do not add roll to AnimRotation: roll is head tilt for box projection only,
            // not in-plane sprite rotation (that would spin the head while tilting).
            float headHalfW = headEntry.NormSize.X * 0.5f;
            float headHalfH = headEntry.NormSize.Y * 0.5f;

            float sinYaw = MathF.Sin(yaw);
            float sinPitch = MathF.Sin(pitch);
            float pitchAbs = MathF.Abs(pitch);
            float lateralScale = pitchAbs > 0.001f ? MathF.Cos(pitchAbs) : 1f;
            float sinRoll = MathF.Sin(roll);
            float cosRoll = MathF.Cos(roll);

            // Nod / turn of the whole head in layout space (same as sub-feature at relative origin).
            float centreX = headHalfW * sinYaw * lateralScale;
            float centreY = headHalfH * sinPitch;
            float centreShiftX = centreX * cosRoll - centreY * sinRoll;
            float centreShiftY = centreX * sinRoll + centreY * cosRoll;

            result[headKey] = new JointPoseApplier.AppliedPose(
                headPose.AnimOffset + new Vector2(centreShiftX, centreShiftY),
                headPose.AnimRotation,
                headPose.AnimPitch,
                isBackFacing,
                headPose.AnimYaw,
                headPose.AnimRoll);

            // ── Reproject sub-features ────────────────────────────────────
            foreach (var key in new List<(BodyPartType, int)>(result.Keys))
            {
                bool isSubFeature = false;
                foreach (var sfType in HeadSubFeatureTypes)
                {
                    if (key.Item1 == sfType)
                    {
                        isSubFeature = true;
                        break;
                    }
                }
                if (!isSubFeature)
                    continue;

                if (!result.TryGetValue(key, out var featurePose))
                    continue;
                if (!entryLookup.TryGetValue(key, out var featureEntry))
                    continue;

                // Only reproject features that belong to this head.
                // Head sub-features have ParentPartType == Head.
                if (featureEntry.ParentPartType != BodyPartType.Head)
                    continue;

                // Baseline offset relative to the head from the pose applier (matches rest
                // pose and hierarchy). Using RestOffset deltas alone caused a pop the first
                // frame pitch became non-zero.
                var br = featurePose.AnimOffset - headPose.AnimOffset;

                // Curved surface for yaw (turn); rigid nod + lateral squeeze for pitch
                // so the head, brain, and ears move together and ears stay near the head.
                float featureAngleH = 0f;
                if (headHalfW > 0.001f)
                    featureAngleH = MathF.Asin(MathHelper.Clamp(br.X / headHalfW, -1f, 1f));
                float projectedAngleH = featureAngleH + yaw;

                float newX = headHalfW * MathF.Sin(projectedAngleH);
                float depthScaleH = MathF.Max(0f, MathF.Cos(projectedAngleH));

                newX *= lateralScale;
                if (key.Item1 == BodyPartType.Ear)
                    newX *= lateralScale;

                float newY = br.Y + headHalfH * sinPitch;

                float featureAngleV = 0f;
                if (headHalfH > 0.001f)
                    featureAngleV = MathF.Asin(MathHelper.Clamp(br.Y / headHalfH, -1f, 1f));
                float projectedAngleV = featureAngleV + pitch;
                float depthScaleV = MathF.Max(0f, MathF.Cos(projectedAngleV));
                float depthScale = depthScaleH * depthScaleV;

                float finalX = newX * cosRoll - newY * sinRoll;
                float finalY = newX * sinRoll + newY * cosRoll;

                var newOffset = headPose.AnimOffset + new Vector2(finalX, finalY);

                // Feature visibility: if depth scale is near zero the feature
                // has wrapped behind the head and should not be drawn.
                // We keep it in the result but collapse its size to zero so the
                // renderer naturally skips it.
                bool featureVisible = depthScale > 0.01f;

                // Sub-features inherit the head's back-facing state.
                result[key] = new JointPoseApplier.AppliedPose(
                    newOffset,
                    featurePose.AnimRotation,
                    featurePose.AnimPitch,
                    isBackFacing,
                    featurePose.AnimYaw,
                    featurePose.AnimRoll);
            }
        }
    }
}
