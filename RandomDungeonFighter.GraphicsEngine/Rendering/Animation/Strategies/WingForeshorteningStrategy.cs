using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Applies wing foreshortening using an elevation model similar to arms.
/// Each wing is a single part extending laterally from the torso.
///
/// Convention (radians, AnimPitch):
///   0 — wing fully spread horizontally (full width visible).
///   +pi/2 — wing raised straight up (foreshortened to minimum width).
///   -pi/2 — wing tucked straight down (foreshortened, behind body).
///   +-pi — wing collapsed against torso (foreshortened to minimum).
///
/// Yaw shifts the wing forward/backward along the body depth axis.
/// IsBackFacing is set when the wing is angled behind the body (negative pitch).
/// </summary>
public sealed class WingForeshorteningStrategy : IForeshorteningStrategy
{
    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        var wingKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.Wing)
                wingKeys.Add(key);
        }

        foreach (var wingKey in wingKeys)
        {
            if (!result.TryGetValue(wingKey, out var wingPose))
                continue;
            if (!entryLookup.TryGetValue(wingKey, out var wingEntry))
                continue;

            float elevation = wingPose.AnimPitch;
            float yaw = wingPose.AnimYaw;

            // Early out if no wing orientation.
            if (MathF.Abs(elevation) < 0.001f && MathF.Abs(yaw) < 0.001f)
                continue;

            elevation = Math.Clamp(elevation, -MathF.PI, MathF.PI);

            // |sin| gives full extension at +-pi/2 (horizontal), 0 at 0 and +-pi.
            // For wings, 0 = spread, so we invert: projScale = |cos(elevation)|
            // meaning full width at 0, compressed at +-pi/2.
            float projScale = MathF.Abs(MathF.Cos(elevation));

            // Foreshortening pitch for renderer height scaling.
            float foreshortPitch = MathF.Abs(elevation);

            // Behind body when wing is angled backward (negative elevation).
            bool isBackFacing = elevation < 0f;

            // Wing attachment point: inner edge of the wing at rest.
            // Left wings have negative X, right wings have positive X.
            float wingSign = wingEntry.RestOffset.X < 0f ? -1f : 1f;
            var attachOffset = wingEntry.RestOffset - new Vector2(wingSign * wingEntry.NormSize.X * 0.5f, 0f);

            // When spread (elevation=0), wing extends outward at full width.
            // When raised/lowered, the lateral extent compresses.
            float projectedHalfW = wingEntry.NormSize.X * 0.5f * projScale;
            var projectedCentre = attachOffset + new Vector2(wingSign * projectedHalfW, 0f);

            // Yaw shifts the wing forward/backward.
            if (MathF.Abs(yaw) > 0.001f)
            {
                projectedCentre.Y += -wingSign * MathF.Sin(yaw) * wingEntry.NormSize.X * 0.3f;
            }

            var newOffset = projectedCentre - wingEntry.RestOffset;

            result[wingKey] = new JointPoseApplier.AppliedPose(
                newOffset,
                wingPose.AnimRotation,
                foreshortPitch,
                isBackFacing,
                wingPose.AnimYaw,
                wingPose.AnimRoll);
        }
    }
}
