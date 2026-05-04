using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Reprojects leg chain parts for spider/arthropod creatures with radially
/// arranged legs extending outward from a central body.
///
/// Key differences from <see cref="LegForeshorteningStrategy"/>:
///   - Eight legs (or more) radiating outward at different rest angles.
///   - Each leg's projection axis is determined by its rest offset direction
///     relative to the torso centre, not a fixed downward direction.
///   - Legs raise/lower along their own radial axis rather than a shared
///     vertical axis.
///
/// Convention (radians, AnimPitch on UpperLeg):
///   0  — leg extended outward at rest angle (full length visible).
///   +PI/2 — leg raised perpendicular to body surface (foreshortened).
///   -PI/2 — leg tucked under the body (foreshortened, back-facing).
///
/// The radial rest angle of each leg is derived from its layout position
/// relative to the torso centre, giving each leg a unique projection axis.
/// </summary>
public sealed class SpiderLegForeshorteningStrategy : IForeshorteningStrategy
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
        // Find torso centre for computing radial directions.
        var torsoKey = (BodyPartType.Torso, 0);
        Vector2 torsoCentre = Vector2.Zero;
        if (entryLookup.TryGetValue(torsoKey, out var torsoEntry))
            torsoCentre = torsoEntry.RestOffset;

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

            // For radial legs, rest (elevation=0) means fully extended outward.
            // Raising (positive pitch) lifts the leg perpendicular to the body
            // surface, foreshortening it. projScale = |cos(elevation)| gives
            // full extension at 0, compressed at +-PI/2.
            float projScale = MathF.Abs(MathF.Cos(elevation));
            float foreshortPitch = MathF.Abs(elevation);

            bool isBackFacing = elevation < 0f;

            // Radial direction: from torso centre toward this leg's rest position.
            var radialVec = ulEntry.RestOffset - torsoCentre;
            float radialLen = radialVec.Length();
            var radialDir = radialLen > 0.001f
                ? radialVec / radialLen
                : new Vector2(1f, 0f);

            // Perpendicular to radial direction (for lateral spread within the leg).
            var perpDir = new Vector2(-radialDir.Y, radialDir.X);

            // Attachment point: inner edge of the upper leg (closest to torso).
            var attachOffset = ulEntry.RestOffset - radialDir * (ulEntry.NormSize.Y * 0.5f);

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

                    // Distance along the radial axis from the attachment point.
                    var partRelative = partEntry.RestOffset - attachOffset;
                    float radialDist = Vector2.Dot(partRelative, radialDir);
                    float lateralDist = Vector2.Dot(partRelative, perpDir);

                    // Project along the radial axis, scaled by elevation.
                    var projectedOffset = attachOffset
                                          + radialDir * (radialDist * projScale)
                                          + perpDir * lateralDist;

                    var newAnimOffset = projectedOffset - partEntry.RestOffset;

                    result[partKey] = new JointPoseApplier.AppliedPose(
                        newAnimOffset, partPose.AnimRotation, foreshortPitch, isBackFacing);
                }
            }
        }
    }
}
