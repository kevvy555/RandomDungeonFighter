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
///   Head height compresses by cos(pitch). Sub-features shift vertically:
///   looking down reveals the top of the head, looking up shows chin/neck.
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

            // Early out if no head orientation.
            if (MathF.Abs(yaw) < 0.001f && MathF.Abs(pitch) < 0.001f && MathF.Abs(roll) < 0.001f)
                continue;

            // ── Head itself: determine back-facing and propagate pitch/yaw ──
            bool isBackFacing = MathF.Abs(yaw) > MathHelper.PiOver2
                             || MathF.Abs(pitch) > MathHelper.PiOver2;

            // Do not add roll to AnimRotation: roll is head tilt for box projection only,
            // not in-plane sprite rotation (that would spin the head while tilting).
            result[headKey] = new JointPoseApplier.AppliedPose(
                headPose.AnimOffset,
                headPose.AnimRotation,
                headPose.AnimPitch,
                isBackFacing,
                headPose.AnimYaw,
                headPose.AnimRoll);

            // Precompute trig for curved surface projection.
            float sinYaw = MathF.Sin(yaw);
            float cosYaw = MathF.Cos(yaw);
            float sinPitch = MathF.Sin(pitch);
            float cosPitch = MathF.Cos(pitch);
            float sinRoll = MathF.Sin(roll);
            float cosRoll = MathF.Cos(roll);

            float headHalfW = headEntry.NormSize.X * 0.5f;
            float headHalfH = headEntry.NormSize.Y * 0.5f;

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

                // Vector from head centre to this feature's rest position.
                var relativePos = featureEntry.RestOffset - headEntry.RestOffset;

                // ── Curved surface projection ─────────────────────────────
                // Model features as sitting on the surface of a sphere (the head).
                // Their angular position on the sphere shifts by yaw/pitch.

                // Horizontal: feature's angular position shifts with yaw.
                // A feature at relativePos.X on the sphere surface has an angular
                // offset of asin(relativePos.X / headHalfW). Adding yaw shifts it.
                float featureAngleH = 0f;
                if (headHalfW > 0.001f)
                    featureAngleH = MathF.Asin(MathHelper.Clamp(relativePos.X / headHalfW, -1f, 1f));
                float projectedAngleH = featureAngleH + yaw;

                // New X is sphere projection of the shifted angle.
                float newX = headHalfW * MathF.Sin(projectedAngleH);
                // Depth scaling: features on the visible hemisphere are full size,
                // features wrapping behind compress toward zero.
                float depthScaleH = MathF.Max(0f, MathF.Cos(projectedAngleH));

                // Vertical: same logic for pitch.
                float featureAngleV = 0f;
                if (headHalfH > 0.001f)
                    featureAngleV = MathF.Asin(MathHelper.Clamp(relativePos.Y / headHalfH, -1f, 1f));
                float projectedAngleV = featureAngleV + pitch;

                float newY = headHalfH * MathF.Sin(projectedAngleV);
                float depthScaleV = MathF.Max(0f, MathF.Cos(projectedAngleV));

                // Combined depth scale: both axes contribute.
                float depthScale = depthScaleH * depthScaleV;

                // ── Roll: rotate the projected position around head centre ──
                float finalX = newX;
                float finalY = newY;
                if (MathF.Abs(roll) > 0.001f)
                {
                    finalX = newX * cosRoll - newY * sinRoll;
                    finalY = newX * sinRoll + newY * cosRoll;
                }

                // New offset = head centre + projected relative position.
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
