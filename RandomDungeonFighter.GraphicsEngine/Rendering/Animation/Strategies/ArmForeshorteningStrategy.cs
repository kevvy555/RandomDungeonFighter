using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Reprojects arm chain parts (UpperArm → LowerArm → Hand → Finger) using a
/// unified elevation model. One elevation angle per arm (UpperArm AnimPitch after
/// hierarchy) controls position collapse toward the shoulder and visible height.
///
/// Convention (radians):
///   0 — arm toward floor / collapsed; ±π/2 — horizontal in front (+) or behind (−); ±π — toward ceiling / collapsed.
/// Negative elevation mirrors extension (chain projects opposite the forward half-space).
/// </summary>
public sealed class ArmForeshorteningStrategy : IForeshorteningStrategy
{
    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        // Collect all UpperArm side indexes.
        var upperArmKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.UpperArm)
                upperArmKeys.Add(key);
        }

        foreach (var uaKey in upperArmKeys)
        {
            int sideIndex = uaKey.Item2;

            if (!result.TryGetValue(uaKey, out var uaPose))
                continue;
            if (!entryLookup.TryGetValue(uaKey, out var uaEntry))
                continue;

            // Elevation is driven exclusively by UpperArm AnimPitch.
            float elevation = Math.Clamp(uaPose.AnimPitch, -MathF.PI, MathF.PI);

            // |sin| gives full extension at horizontal; 0 at vertical (collapsed).
            float projScale = MathF.Abs(MathF.Sin(elevation));
            // foreshortPitch drives renderer height scaling via cos(pitch).
            float foreshortPitch = MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Shoulder point: top of the UpperArm at rest.
            var shoulderOffset = uaEntry.RestOffset - new Vector2(0f, uaEntry.NormSize.Y * 0.5f);

            // Direction the arm extends when raised (follows the UpperArm rotation).
            float rot = uaPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
            var perpDir  = new Vector2(MathF.Cos(rot),  MathF.Sin(rot));

            // ---- Project UpperArm, LowerArm, Hand along the arm chain ----
            foreach (var partType in new[] { BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand })
            {
                var partKey = (partType, sideIndex);
                if (!result.TryGetValue(partKey, out var partPose))
                    continue;
                if (!entryLookup.TryGetValue(partKey, out var partEntry))
                    continue;

                float yDist         = partEntry.RestOffset.Y - shoulderOffset.Y;
                float lateralOffset = partEntry.RestOffset.X - uaEntry.RestOffset.X;

                var projectedPos = shoulderOffset
                                   + chainDir * (yDist * projScale * depthSign)
                                   + perpDir  * lateralOffset;
                var newOffset = projectedPos - partEntry.RestOffset;

                // UpperArm uses arm-level foreshortPitch only.
                // LowerArm and Hand add their own local pitch (elbow/wrist flex) on top so
                // inspector-driven pitch on those joints also foreshortens their sprite.
                float localPitch = partType == BodyPartType.UpperArm ? 0f : partPose.AnimPitch;
                float finalPitch = foreshortPitch + localPitch;

                // LowerArm and Finger should not be independently rotatable; carry the
                // accumulated rotation from the chain (AnimRotation) unchanged so the
                // parts track the arm direction, but clear any local rotation the
                // hierarchy applier may have added on top.
                result[partKey] = new JointPoseApplier.AppliedPose(newOffset, partPose.AnimRotation, finalPitch, isBackFacing);
            }

            // ---- Project Fingers anchored to the Hand's projected position ----
            // Fingers orbit the projected hand centre when the wrist rotates rather than
            // being reprojected independently from the shoulder.
            var handKey = (BodyPartType.Hand, sideIndex);
            if (result.TryGetValue(handKey, out var handApplied) &&
                entryLookup.TryGetValue(handKey, out var handEntry))
            {
                var handProjectedCentre = handEntry.RestOffset + handApplied.AnimOffset;

                // Delta rotation the wrist adds beyond the raw arm direction.
                float handRotationDelta = handApplied.AnimRotation - rot;

                int sideParity = sideIndex % 2;
                var fingerKeys = new List<(BodyPartType, int)>();
                foreach (var k in result.Keys)
                {
                    if (k.Item1 == BodyPartType.Finger && k.Item2 % 2 == sideParity)
                        fingerKeys.Add(k);
                }

                foreach (var fingerKey in fingerKeys)
                {
                    if (!result.TryGetValue(fingerKey, out var fingerPose))
                        continue;
                    if (!entryLookup.TryGetValue(fingerKey, out var fingerEntry))
                        continue;

                    // Rotate the finger's rest offset relative to the hand by the wrist
                    // delta so fingers orbit correctly when the wrist rotates.
                    var fingerRelToHand  = fingerEntry.RestOffset - handEntry.RestOffset;
                    var rotatedFingerRel = RotateVector(fingerRelToHand, handRotationDelta);
                    var fingerProjected  = handProjectedCentre + rotatedFingerRel;
                    var newFingerOffset  = fingerProjected - fingerEntry.RestOffset;

                    // Combine arm-level foreshortening with any local finger pitch (curl).
                    float finalFingerPitch = foreshortPitch + fingerPose.AnimPitch;

                    // Fingers share the hand's world rotation — they do not rotate
                    // independently from it.
                    result[fingerKey] = new JointPoseApplier.AppliedPose(
                        newFingerOffset, handApplied.AnimRotation, finalFingerPitch, isBackFacing);
                }
            }

            // ---- Shoulder cap: stays at rest, inverse foreshortening ----
            const float MaxShoulderPitch = 0.6435f; // arccos(0.8)
            var shoulderKey = (BodyPartType.Shoulder, sideIndex);
            if (result.TryGetValue(shoulderKey, out var shPose))
            {
                float shoulderPitch = MathF.Min(MathF.Abs(elevation), MaxShoulderPitch);
                result[shoulderKey] = new JointPoseApplier.AppliedPose(
                    shPose.AnimOffset, shPose.AnimRotation, shoulderPitch, isBackFacing);
            }
        }
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
