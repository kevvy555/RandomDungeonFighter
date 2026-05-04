using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Shared helpers for leg-chain foreshortening when the humanoid layout intentionally
/// stacks UpperLeg, LowerLeg, and Foot at the same <see cref="LimbLayoutEntry.RestOffset.Y"/>
/// (top-down overlap). In that case the scalar along the leg must come from cumulative
/// segment lengths instead of rest Y deltas, which would otherwise be identical for every link.
/// </summary>
internal static class LegChainLayoutProjection
{
    internal const float OverlapEpsilon = 0.0005f;

    internal static bool IsDegenerateOverlappedColumn(
        LimbLayoutEntry upperLeg,
        LimbLayoutEntry? lowerLeg,
        LimbLayoutEntry? foot)
    {
        if (lowerLeg == null || foot == null)
            return false;

        return MathF.Abs(lowerLeg.RestOffset.Y - upperLeg.RestOffset.Y) < OverlapEpsilon
            && MathF.Abs(foot.RestOffset.Y - upperLeg.RestOffset.Y) < OverlapEpsilon;
    }

    /// <summary>
    /// Distance from the hip (top of upper leg) to this part's layout centre, measured
    /// along +Y in layout space (positive toward the feet). When the leg column is overlapped,
    /// uses synthetic centres from <see cref="LimbLayoutEntry.NormSize.Y"/> segment lengths.
    /// </summary>
    internal static float ChainScalarFromHipTopY(
        BodyPartType partType,
        LimbLayoutEntry upperLeg,
        LimbLayoutEntry? lowerLeg,
        LimbLayoutEntry? foot,
        LimbLayoutEntry partEntry,
        Vector2 hipTop)
    {
        float layoutScalar = partEntry.RestOffset.Y - hipTop.Y;

        if (!IsDegenerateOverlappedColumn(upperLeg, lowerLeg, foot)
            || partType is not (BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot))
            return layoutScalar;

        float hipTopY = hipTop.Y;
        // lowerLeg and foot are non-null when the overlapped column check passes.
        var ll = lowerLeg!;
        var ft = foot!;
        return partType switch
        {
            BodyPartType.UpperLeg => hipTopY + upperLeg.NormSize.Y * 0.5f - hipTopY,
            BodyPartType.LowerLeg => hipTopY + upperLeg.NormSize.Y + ll.NormSize.Y * 0.5f - hipTopY,
            BodyPartType.Foot => hipTopY + upperLeg.NormSize.Y + ll.NormSize.Y + ft.NormSize.Y * 0.5f - hipTopY,
            _ => layoutScalar,
        };
    }

    /// <summary>
    /// Thigh and shin foreshorten like arms (edge-on when the leg hangs toward the floor).
    /// The foot on the ground is the opposite: full footprint when the leg is vertical,
    /// edge-on (thin) when the thigh reaches horizontal — sole points into the camera.
    /// </summary>
    internal static float FootToeElevationPitch(float thighForeshortPitch, bool flatOrientation)
    {
        if (flatOrientation) return 0f;
        return MathF.PI / 2f - thighForeshortPitch;
    }
}
