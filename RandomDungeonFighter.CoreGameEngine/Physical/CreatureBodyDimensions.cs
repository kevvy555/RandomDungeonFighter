using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Reads live body dimensions from <see cref="BodyPartComponent"/> lists (same units as part library).
/// </summary>
public static class CreatureBodyDimensions
{
    /// <summary>
    /// Returns the widest non-severed torso <see cref="BodyPartComponent.Width"/> in pixels, or <paramref name="minimumWidthPx"/> when missing.
    /// </summary>
    public static float GetTorsoWidthPx(IReadOnlyList<BodyPartComponent> bodyParts, float minimumWidthPx = 1f)
    {
        if (bodyParts is null || bodyParts.Count == 0)
            return minimumWidthPx;

        var best = 0.0;
        foreach (var p in bodyParts)
        {
            if (p.PartType != BodyPartType.Torso || p.IsSevered)
                continue;
            if (p.Width > best)
                best = p.Width;
        }

        if (best < 1e-6)
            return minimumWidthPx;

        return (float)System.Math.Max(minimumWidthPx, best);
    }
}
