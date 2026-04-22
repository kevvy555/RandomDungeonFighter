using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Reprojects the leg chain (UpperLeg → LowerLeg → Foot → Toe) using a unified
/// elevation model identical to <see cref="ArmForeshorteningStrategy"/>.
///
/// One elevation angle per leg (UpperLeg AnimPitch after hierarchy) controls
/// position collapse toward the hip and visible height.
///
/// Convention (radians, UpperLeg elevation):
///   0       — leg toward floor / collapsed under torso.
///   +PI/2   — horizontal in front (kick forward).
///   -PI/2   — horizontal behind (kick backward).
///   +/-PI   — toward ceiling / collapsed.
/// Foot / toe sprite pitch uses the complement of the thigh foreshort pitch so the sole
/// reads full at elevation 0 and thins toward a vertical slice as the thigh reaches horizontal.
///
/// Local pitch on LowerLeg and Foot (knee/ankle flex) is added on top of the
/// elevation foreshortPitch for thigh/shin. Foot and toe use the complementary
/// elevation pitch (full sole when the leg hangs, thin when the leg is horizontal)
/// plus local ankle/toe flex. Cumulative chain-shift compensates for centre-based
/// cos(pitch) height scaling so that child sprites stay connected to their parents.
///
/// Body offset (opt-in):
///   When <see cref="ForeshorteningContext.ApplyLegPlantBodyShift"/> is true, the offset may be
///   written to <see cref="ForeshorteningContext.BodyOffset"/> for <see cref="JointPoseApplier"/>
///   as a whole-body visual shift. Default is false so the torso stays fixed while pitching legs.
///
/// Prone / Supine:
///   When <see cref="BodyOrientation"/> is not Standing, limb positions still
///   follow the animation pose (spread limbs for a death pose project correctly),
///   but all height-compression pitches are zeroed so every sprite renders at
///   full size in the top-down camera plane. Body offset is suppressed.
/// </summary>
public sealed class LegForeshorteningStrategy : IForeshorteningStrategy
{
    // arccos(0.8) — same inverse foreshortening cap as the arm shoulder cap.
    // Applied to the Hip body part when one is added; no-ops gracefully until then.
    private const float MaxHipPitch = 0.6435f;

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup,
        ForeshorteningContext context)
    {
        bool flatOrientation = context.Orientation != BodyOrientation.Standing;

        // Foot AnimOffsets keyed by sideIndex — used later for body-offset calculation.
        var footAnimOffsets = new Dictionary<int, Vector2>();

        // Collect all UpperLeg side indexes.
        var upperLegKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.UpperLeg)
                upperLegKeys.Add(key);
        }

        foreach (var ulKey in upperLegKeys)
        {
            int sideIndex = ulKey.Item2;

            if (!result.TryGetValue(ulKey, out var ulPose))
                continue;
            if (!entryLookup.TryGetValue(ulKey, out var ulEntry))
                continue;

            float rawElevation = Math.Clamp(ulPose.AnimPitch, -MathF.PI, MathF.PI);

            // Prone/Supine: limb positions still follow the animation pose
            // (so a death spread pose positions parts correctly), but all height
            // compression is removed so every sprite renders at full size in the
            // top-down camera plane.
            float elevation      = rawElevation;
            float projScale      = MathF.Abs(MathF.Sin(elevation));
            float foreshortPitch = flatOrientation ? 0f : MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            float depthSign    = elevation < 0f ? -1f : 1f;
            bool  isBackFacing = elevation < 0f;

            var hipOffset = ulEntry.RestOffset - new Vector2(0f, ulEntry.NormSize.Y * 0.5f);

            entryLookup.TryGetValue((BodyPartType.LowerLeg, sideIndex), out var llLayoutEntry);
            entryLookup.TryGetValue((BodyPartType.Foot, sideIndex), out var footLayoutEntry);

            float rot      = ulPose.AnimRotation;
            var   chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
            var   perpDir  = new Vector2(MathF.Cos(rot),  MathF.Sin(rot));

            float basePitchScale       = MathF.Max(MathF.Cos(MathF.Abs(foreshortPitch)), 0.1f);
            float cumulativeChainShift = 0f;

            foreach (var partType in new[] { BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot })
            {
                var partKey = (partType, sideIndex);
                if (!result.TryGetValue(partKey, out var partPose))
                    continue;
                if (!entryLookup.TryGetValue(partKey, out var partEntry))
                    continue;

                float yDist = LegChainLayoutProjection.ChainScalarFromHipTopY(
                    partType, ulEntry, llLayoutEntry, footLayoutEntry, partEntry, hipOffset);
                float lateralOffset = partEntry.RestOffset.X - ulEntry.RestOffset.X;

                var projectedPos = hipOffset
                                   + chainDir * (yDist * projScale * depthSign)
                                   + perpDir  * lateralOffset;

                // UpperLeg uses elevation foreshortPitch only.
                // LowerLeg adds local knee pitch to foreshortPitch (same convention as arms).
                // Foot uses complementary elevation pitch so the sole is full when the leg
                // hangs and thins when the thigh swings horizontal; local pitch is ankle flex.
                float localPitch = partType == BodyPartType.UpperLeg ? 0f : (flatOrientation ? 0f : partPose.AnimPitch);
                float elevationPitch = partType == BodyPartType.Foot
                    ? LegChainLayoutProjection.FootToeElevationPitch(foreshortPitch, flatOrientation)
                    : foreshortPitch;
                float finalPitch = elevationPitch + localPitch;

                // Compensate for centre-based height scaling in the renderer.
                // foreshortPitch is balanced by projScale, but localPitch shrinks further
                // without a position adjustment, opening gaps between parts.
                float fullPitchScale = MathF.Max(MathF.Cos(MathF.Abs(finalPitch)), 0.1f);
                float extraShrinkage = partEntry.NormSize.Y * MathF.Max(basePitchScale - fullPitchScale, 0f);

                float totalShift = cumulativeChainShift + extraShrinkage * 0.5f;
                if (totalShift > 0f)
                    projectedPos -= chainDir * depthSign * totalShift;

                cumulativeChainShift += extraShrinkage;

                var newOffset = projectedPos - partEntry.RestOffset;
                result[partKey] = new JointPoseApplier.AppliedPose(newOffset, partPose.AnimRotation, finalPitch, isBackFacing);

                if (partType == BodyPartType.Foot)
                    footAnimOffsets[sideIndex] = newOffset;
            }

            // ---- Project Toes ----
            // Toes are projected from the hip using the same chain geometry and inherit
            // the full cumulativeChainShift accumulated from the foot ancestors.
            var footKey = (BodyPartType.Foot, sideIndex);
            result.TryGetValue(footKey, out var footApplied);
            float footWorldRot = footApplied.AnimRotation;

            int sideParity = sideIndex % 2;
            var toeKeys = new List<(BodyPartType, int)>();
            foreach (var k in result.Keys)
            {
                if (k.Item1 == BodyPartType.Toe && k.Item2 % 2 == sideParity)
                    toeKeys.Add(k);
            }

            foreach (var toeKey in toeKeys)
            {
                if (!result.TryGetValue(toeKey, out var toePose))
                    continue;
                if (!entryLookup.TryGetValue(toeKey, out var toeEntry))
                    continue;

                float yDist         = toeEntry.RestOffset.Y - hipOffset.Y;
                float lateralOffset = toeEntry.RestOffset.X - ulEntry.RestOffset.X;

                var projectedPos = hipOffset
                                   + chainDir * (yDist * projScale * depthSign)
                                   + perpDir  * lateralOffset;

                float toePitchLocal = flatOrientation ? 0f : toePose.AnimPitch;
                float finalToePitch = LegChainLayoutProjection.FootToeElevationPitch(foreshortPitch, flatOrientation)
                                      + toePitchLocal;

                float toeFullScale = MathF.Max(MathF.Cos(MathF.Abs(finalToePitch)), 0.1f);
                float toeExtra     = toeEntry.NormSize.Y * MathF.Max(basePitchScale - toeFullScale, 0f);
                float toeShift     = cumulativeChainShift + toeExtra * 0.5f;
                if (toeShift > 0f)
                    projectedPos -= chainDir * depthSign * toeShift;

                var newToeOffset = projectedPos - toeEntry.RestOffset;
                result[toeKey] = new JointPoseApplier.AppliedPose(
                    newToeOffset, footWorldRot, finalToePitch, isBackFacing);
            }

            // ---- Hip cap (future-proofed — activates when Hip is added to BodyPartType) ----
        }

        // ---- Optional whole-body shift from planted feet (opt-in) ----
        // When both legs are planted and their feet both moved in the same
        // direction, shift the entire body by the average foot displacement.
        // Off by default: symmetric inspector leg pitch would otherwise drag the torso.
        // Skipped when flat (Prone/Supine) or airborne.
        if (context.ApplyLegPlantBodyShift
            && !flatOrientation
            && !context.GroundContact.IsAirborne
            && footAnimOffsets.Count >= 2)
        {
            bool allPlanted  = true;
            var  totalOffset = Vector2.Zero;
            int  plantedCount = 0;

            foreach (var kvp in footAnimOffsets)
            {
                var legState = context.GroundContact.GetLegState(kvp.Key);
                if (legState == LegPlantState.Planted)
                {
                    totalOffset += kvp.Value;
                    plantedCount++;
                }
                else
                {
                    allPlanted = false;
                }
            }

            // Only shift when ALL tracked legs are planted (both feet on ground).
            if (allPlanted && plantedCount >= 2)
                context.BodyOffset = totalOffset / plantedCount;
        }
    }

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        // Delegate to context-aware path with a default standing/fully-grounded context.
        PostProcess(result, entryLookup,
            new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing,
                applyLegPlantBodyShift: false));
    }
}
