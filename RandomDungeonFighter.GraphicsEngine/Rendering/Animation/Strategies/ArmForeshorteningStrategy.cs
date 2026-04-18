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
    /// <summary>
    /// Arm chain part types in parent-to-child order.
    /// </summary>
    private static readonly BodyPartType[] ArmChainTypes =
    [
        BodyPartType.UpperArm,
        BodyPartType.LowerArm,
        BodyPartType.Hand,
        BodyPartType.Finger
    ];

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

            // Elevation is driven exclusively by AnimPitch.
            float elevation = uaPose.AnimPitch;
            elevation = Math.Clamp(elevation, -MathF.PI, MathF.PI);

            // |sin| gives full extension at ±π/2 (horizontal front / horizontal back); 0 at 0 and ±π.
            float projScale = MathF.Abs(MathF.Sin(elevation));
            // foreshortPitch drives renderer height scaling via cos(pitch).
            float foreshortPitch = MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            // Forward half-space (+elevation): extend along chainDir. Behind (−elevation): opposite depth.
            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Shoulder point: top of the UpperArm at rest (attachment to torso).
            var shoulderOffset = uaEntry.RestOffset - new Vector2(0f, uaEntry.NormSize.Y * 0.5f);

            // Direction the arm extends when raised: follows the rotation vector.
            float rot = uaPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));

            // Perpendicular to the chain direction — used to preserve lateral spread.
            var perpDir = new Vector2(MathF.Cos(rot), MathF.Sin(rot));

            // Reproject each arm chain part for this side.
            foreach (var partType in ArmChainTypes)
            {
                IEnumerable<(BodyPartType, int)> partKeys;
                if (partType == BodyPartType.Finger)
                {
                    int sideParity = sideIndex % 2;
                    var fingerKeys = new List<(BodyPartType, int)>();
                    foreach (var k in result.Keys)
                    {
                        if (k.Item1 == BodyPartType.Finger && k.Item2 % 2 == sideParity)
                            fingerKeys.Add(k);
                    }
                    partKeys = fingerKeys;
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

                    // Along-chain distance: use only the Y component.
                    float yDist = partEntry.RestOffset.Y - shoulderOffset.Y;

                    // Lateral offset from the upper arm centre.
                    float lateralOffset = partEntry.RestOffset.X - uaEntry.RestOffset.X;

                    // Projected position along the arm axis + perpendicular lateral spread.
                    var projectedOffset = shoulderOffset
                                          + chainDir * (yDist * projScale * depthSign)
                                          + perpDir * lateralOffset;

                    var newAnimOffset = projectedOffset - partEntry.RestOffset;

                    result[partKey] = new JointPoseApplier.AppliedPose(newAnimOffset, partPose.AnimRotation, foreshortPitch, isBackFacing);
                }
            }

            // Shoulder cap: stays at rest position, inverse foreshortening.
            const float MaxShoulderPitch = 0.6435f; // arccos(0.8)
            var shoulderKey = (BodyPartType.Shoulder, sideIndex);
            if (result.TryGetValue(shoulderKey, out var shPose))
            {
                float shoulderPitch = MathF.Min(MathF.Abs(elevation), MaxShoulderPitch);
                result[shoulderKey] = new JointPoseApplier.AppliedPose(shPose.AnimOffset, shPose.AnimRotation, shoulderPitch, isBackFacing);
            }
        }
    }
}
