using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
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
///
/// When <see cref="BodyOrientation"/> is Prone or Supine the arm chain is still
/// projected from the shoulder (so a spread death pose positions arms correctly),
/// but all height-compression pitches are zeroed so sprites render at full size.
/// </summary>
public sealed class ArmForeshorteningStrategy : IForeshorteningStrategy
{
    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup,
        ForeshorteningContext context)
    {
        bool flatOrientation = context.Orientation != BodyOrientation.Standing;
        ProcessArms(result, entryLookup, flatOrientation);
    }

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
        => ProcessArms(result, entryLookup, flatOrientation: false);

    private static void ProcessArms(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup,
        bool flatOrientation)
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
            // Prone/Supine: positions still follow the animation pose but
            // all height compression is removed (sprites render at full size).
            float foreshortPitch = flatOrientation ? 0f : MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Shoulder point: top of the UpperArm at rest.
            var shoulderOffset = uaEntry.RestOffset - new Vector2(0f, uaEntry.NormSize.Y * 0.5f);

            // Direction the arm extends when raised (follows the UpperArm rotation).
            float rot = uaPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
            var perpDir  = new Vector2(MathF.Cos(rot),  MathF.Sin(rot));

            // ---- Project UpperArm, LowerArm, Hand along the arm chain ----
            // Track cumulative bottom-edge retreat caused by local pitch so that
            // children stay connected when a parent shrinks from cos(pitch) scaling.
            // foreshortPitch shrinkage is already balanced by projScale — only the
            // additional localPitch component creates gaps.
            float basePitchScale = MathF.Max(MathF.Cos(MathF.Abs(foreshortPitch)), 0.1f);
            float cumulativeChainShift = 0f;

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

                // UpperArm uses arm-level foreshortPitch only.
                // LowerArm and Hand add their own local pitch (elbow/wrist flex) on top so
                // inspector-driven pitch on those joints also foreshortens their sprite.
                float localPitch = partType == BodyPartType.UpperArm ? 0f : (flatOrientation ? 0f : partPose.AnimPitch);
                float finalPitch = foreshortPitch + localPitch;

                // Compensate for centre-based height scaling in the renderer.
                // The renderer shrinks drawn height by cos(finalPitch), centred on the
                // projected position. foreshortPitch is balanced by projScale, but
                // localPitch shrinks further without a position adjustment, opening gaps.
                // Shift this part toward the parent by half its own extra shrinkage
                // (anchors the parent-facing edge) plus the cumulative bottom-edge
                // retreat from all ancestors above it in the chain.
                float fullPitchScale = MathF.Max(MathF.Cos(MathF.Abs(finalPitch)), 0.1f);
                float extraShrinkage = partEntry.NormSize.Y * MathF.Max(basePitchScale - fullPitchScale, 0f);

                float totalShift = cumulativeChainShift + extraShrinkage * 0.5f;
                if (totalShift > 0f)
                    projectedPos -= chainDir * depthSign * totalShift;

                cumulativeChainShift += extraShrinkage;

                var newOffset = projectedPos - partEntry.RestOffset;
                result[partKey] = new JointPoseApplier.AppliedPose(newOffset, partPose.AnimRotation, finalPitch, isBackFacing);
            }

            // ---- Project Fingers anchored to the shoulder origin ----
            var handKey = (BodyPartType.Hand, sideIndex);
            result.TryGetValue(handKey, out var handApplied);

            float handWorldRot = handApplied.AnimRotation;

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

                float yDist = fingerEntry.RestOffset.Y - shoulderOffset.Y;
                // Lateral offset from the UpperArm centre — same reference point as the
                // chain parts above. This preserves each finger's rest-layout distance
                // from the hand centre while also including the hand-to-UA offset that
                // the perpDir projection requires for correct alignment.
                float lateralOffset = fingerEntry.RestOffset.X - uaEntry.RestOffset.X;

                var projectedPos = shoulderOffset
                                   + chainDir * (yDist * projScale * depthSign)
                                   + perpDir  * lateralOffset;

                float finalFingerPitch = foreshortPitch + (flatOrientation ? 0f : fingerPose.AnimPitch);

                // Apply the same cumulative chain shift from ancestors, plus this
                // finger's own local-pitch self-correction if applicable.
                float fingerFullScale = MathF.Max(MathF.Cos(MathF.Abs(finalFingerPitch)), 0.1f);
                float fingerExtra = fingerEntry.NormSize.Y * MathF.Max(basePitchScale - fingerFullScale, 0f);
                float fingerShift = cumulativeChainShift + fingerExtra * 0.5f;
                if (fingerShift > 0f)
                    projectedPos -= chainDir * depthSign * fingerShift;

                var newFingerOffset = projectedPos - fingerEntry.RestOffset;

                result[fingerKey] = new JointPoseApplier.AppliedPose(
                    newFingerOffset, handWorldRot, finalFingerPitch, isBackFacing);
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
}
