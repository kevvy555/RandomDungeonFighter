using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Reprojects leg chain parts (UpperLeg -> LowerLeg -> Foot -> Toe) using a
/// unified elevation model identical to <see cref="ArmForeshorteningStrategy"/>.
///
/// At rest (elevation 0) legs point straight down and are foreshortened under
/// the torso. As pitch increases toward +/-PI/2 the chain extends outward into
/// the horizontal plane. The torso covers leg roots via draw-order priority
/// (no explicit hip cap needed — the torso already draws on top).
///
/// Convention (radians):
///   0  — leg toward floor / collapsed under torso.
///   +PI/2 — horizontal in front (kick forward).
///   -PI/2 — horizontal behind (kick backward).
///   +/-PI — toward ceiling / collapsed.
/// </summary>
public sealed class LegForeshorteningStrategy : IForeshorteningStrategy
{
    /// <summary>
    /// Leg chain part types in parent-to-child order.
    /// </summary>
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

            // Elevation driven by AnimPitch (same model as arms).
            float elevation = ulPose.AnimPitch;
            elevation = Math.Clamp(elevation, -MathF.PI, MathF.PI);

            // |sin| -> full extension at +/-PI/2; 0 at 0 and +/-PI.
            float projScale = MathF.Abs(MathF.Sin(elevation));
            // foreshortPitch drives renderer height scaling via cos(pitch).
            float foreshortPitch = MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            // Forward half-space (+elevation): extend along chainDir.
            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Hip point: top of the UpperLeg at rest (attachment to torso).
            var hipOffset = ulEntry.RestOffset - new Vector2(0f, ulEntry.NormSize.Y * 0.5f);

            // Direction the leg extends when raised.
            float rot = ulPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));

            // Perpendicular — preserves lateral spread (toe splay).
            var perpDir = new Vector2(MathF.Cos(rot), MathF.Sin(rot));

            // Reproject each leg chain part for this side.
            foreach (var partType in LegChainTypes)
            {
                IEnumerable<(BodyPartType, int)> partKeys;
                if (partType == BodyPartType.Toe)
                {
                    // Collect all toes matching this leg's side parity (mirrors finger logic).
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

                    // Along-chain distance (Y component only — same as arm logic).
                    float yDist = partEntry.RestOffset.Y - hipOffset.Y;

                    // Lateral offset from the upper leg centre.
                    float lateralOffset = partEntry.RestOffset.X - ulEntry.RestOffset.X;

                    // Projected position along the leg axis + perpendicular lateral spread.
                    var projectedOffset = hipOffset
                                          + chainDir * (yDist * projScale * depthSign)
                                          + perpDir * lateralOffset;

                    var newAnimOffset = projectedOffset - partEntry.RestOffset;

                    result[partKey] = new JointPoseApplier.AppliedPose(newAnimOffset, partPose.AnimRotation, foreshortPitch, isBackFacing);
                }
            }
        }
    }
}
