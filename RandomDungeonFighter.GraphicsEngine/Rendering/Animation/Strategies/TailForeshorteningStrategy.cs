using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Applies tail foreshortening based on pitch (curl up/down) and yaw (swing left/right).
/// The tail is a single-segment part attached below/behind the torso.
///
/// Convention (radians):
///   Pitch 0 — tail hanging down at rest (full length visible).
///   Pitch +pi/2 — tail curled up behind the body (foreshortened).
///   Pitch -pi/2 — tail extended straight forward (foreshortened, in front).
///
/// Yaw swings the tail laterally. At higher yaw angles the tail wraps
/// around the body and foreshortens.
///
/// IsBackFacing is set when the tail curls forward past the body midline
/// (negative pitch beyond -pi/2).
/// </summary>
public sealed class TailForeshorteningStrategy : IForeshorteningStrategy
{
    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        var tailKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.Tail)
                tailKeys.Add(key);
        }

        foreach (var tailKey in tailKeys)
        {
            if (!result.TryGetValue(tailKey, out var tailPose))
                continue;
            if (!entryLookup.TryGetValue(tailKey, out var tailEntry))
                continue;

            float pitch = tailPose.AnimPitch;
            float yaw = tailPose.AnimYaw;

            // Early out if no tail orientation.
            if (MathF.Abs(pitch) < 0.001f && MathF.Abs(yaw) < 0.001f)
                continue;

            pitch = Math.Clamp(pitch, -MathF.PI, MathF.PI);

            // Tail attachment point: top of the tail at rest (where it meets the torso).
            var attachOffset = tailEntry.RestOffset - new Vector2(0f, tailEntry.NormSize.Y * 0.5f);

            // Vertical projection: at rest (pitch=0) tail hangs full length downward.
            // As pitch increases, the tail curls — visible length compresses.
            // projScale = |cos(pitch)|: full at 0, zero at +-pi/2.
            float projScale = MathF.Abs(MathF.Cos(pitch));
            float foreshortPitch = MathF.Abs(pitch);

            // Tail curling forward past midline is "back-facing" from the tail's
            // perspective (the underside/inner surface faces the viewer).
            bool isBackFacing = pitch < -MathHelper.PiOver2 || pitch > MathHelper.PiOver2;

            // Projected tail centre: attachment point + compressed half-length downward.
            float projectedHalfH = tailEntry.NormSize.Y * 0.5f * projScale;
            var projectedCentre = attachOffset + new Vector2(0f, projectedHalfH);

            // Yaw swings the tail laterally.
            if (MathF.Abs(yaw) > 0.001f)
            {
                float lateralSwing = MathF.Sin(yaw) * tailEntry.NormSize.Y * 0.5f;
                projectedCentre.X += lateralSwing;
            }

            var newOffset = projectedCentre - tailEntry.RestOffset;

            result[tailKey] = new JointPoseApplier.AppliedPose(
                newOffset,
                tailPose.AnimRotation,
                foreshortPitch,
                isBackFacing,
                tailPose.AnimYaw,
                tailPose.AnimRoll);
        }
    }
}
