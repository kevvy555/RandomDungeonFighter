using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Reprojects leg chain parts for quadruped creatures (dogs, horses, etc.)
/// using the same chain types as humanoid legs (UpperLeg -> LowerLeg -> Foot -> Toe)
/// but with a horizontal body orientation and four-leg layout.
///
/// Key differences from <see cref="LegForeshorteningStrategy"/>:
///   - Four legs instead of two (front-left, front-right, back-left, back-right).
///   - Legs hang vertically at rest beneath a horizontal torso.
///   - Forward stride (positive pitch) extends in the direction of travel.
///   - Reversed knee geometry on hind legs: the hock bends backward rather
///     than forward. This is handled by the rest-offset layout rather than
///     special-case projection — the strategy projects identically for all legs;
///     the layout system places hind-leg joints with the appropriate offset.
///
/// Convention (radians, AnimPitch on UpperLeg):
///   0  — leg vertical beneath the body (rest position).
///   +PI/2 — leg extended forward horizontally.
///   -PI/2 — leg extended backward horizontally.
/// </summary>
public sealed class QuadrupedLegForeshorteningStrategy : IForeshorteningStrategy
{
    private static readonly BodyPartType[] LegChainTypes =
    [
        BodyPartType.UpperLeg,
        BodyPartType.LowerLeg,
        BodyPartType.Foot,
        BodyPartType.Toe
    ];

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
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

            float elevation = ulPose.AnimPitch;
            elevation = Math.Clamp(elevation, -MathF.PI, MathF.PI);

            // Projection: |sin| gives full extension at +-PI/2, 0 at rest.
            float projScale = MathF.Abs(MathF.Sin(elevation));
            float foreshortPitch = MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Hip point: top of the UpperLeg at rest.
            var hipOffset = ulEntry.RestOffset - new Vector2(0f, ulEntry.NormSize.Y * 0.5f);

            entryLookup.TryGetValue((BodyPartType.LowerLeg, sideIndex), out var llLayoutEntry);
            entryLookup.TryGetValue((BodyPartType.Foot, sideIndex), out var footLayoutEntry);

            // Chain direction follows the leg's rotation.
            float rot = ulPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));
            var perpDir = new Vector2(MathF.Cos(rot), MathF.Sin(rot));

            foreach (var partType in LegChainTypes)
            {
                IEnumerable<(BodyPartType, int)> partKeys;
                if (partType == BodyPartType.Toe)
                {
                    int sideParity = sideIndex % 2;
                    var toeKeys = new List<(BodyPartType, int)>();
                    foreach (var k in result.Keys)
                    {
                        if (k.Item1 == BodyPartType.Toe && k.Item2 % 2 == sideParity)
                            toeKeys.Add(k);
                    }
                    partKeys = toeKeys;
                }
                else
                {
                    partKeys = [(partType, sideIndex)];
                }

                foreach (var partKey in partKeys)
                {
                    if (!result.TryGetValue(partKey, out var partPose))
                        continue;
                    if (!entryLookup.TryGetValue(partKey, out var partEntry))
                        continue;

                    float yDist = LegChainLayoutProjection.ChainScalarFromHipTopY(
                        partKey.Item1, ulEntry, llLayoutEntry, footLayoutEntry, partEntry, hipOffset);
                    float lateralOffset = partEntry.RestOffset.X - ulEntry.RestOffset.X;

                    var projectedOffset = hipOffset
                                          + chainDir * (yDist * projScale * depthSign)
                                          + perpDir * lateralOffset;

                    var newAnimOffset = projectedOffset - partEntry.RestOffset;

                    float appliedPitch = partKey.Item1 switch
                    {
                        BodyPartType.Foot or BodyPartType.Toe =>
                            LegChainLayoutProjection.FootToeElevationPitch(foreshortPitch, flatOrientation: false)
                            + partPose.AnimPitch,
                        _ => foreshortPitch,
                    };

                    result[partKey] = new JointPoseApplier.AppliedPose(
                        newAnimOffset, partPose.AnimRotation, appliedPitch, isBackFacing);
                }
            }
        }
    }
}
