using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Pure presentation helpers used by <see cref="MonsterRenderer"/> (swing rotation, movement, hand sides).
/// </summary>
public static class MonsterPresentationPolicy
{
    public const float DefaultSwingArcDegrees = 90f;

    public static float ComputeLegacySwingRotation(
        float swingTimer,
        float swingDuration,
        float swingArcDegrees = DefaultSwingArcDegrees)
    {
        if (swingTimer <= 0f || swingDuration <= 0f)
            return 0f;

        var t = 1f - (swingTimer / swingDuration);
        var halfArc = MathHelper.ToRadians(swingArcDegrees * 0.5f);
        return MathHelper.Lerp(-halfArc, halfArc, t);
    }

    public static bool IsMonsterVisuallyMoving(
        AiBehavior behavior,
        int? pathLength,
        int pathIndex)
    {
        if (behavior == AiBehavior.Attack)
            return false;
        if (pathLength is not int len || len <= 0)
            return false;
        return pathIndex < len;
    }

    public static IReadOnlyList<int>? ResolveHeldItemHandSides(
        IReadOnlyList<int>? gripHandSideIndexes,
        IReadOnlyList<BodyPartComponent> bodyParts)
    {
        if (gripHandSideIndexes is { Count: > 0 })
            return gripHandSideIndexes;

        foreach (var p in bodyParts)
        {
            if (p.PartType == BodyPartType.Hand && !p.IsSevered)
                return new[] { p.SideIndex };
        }

        return null;
    }
}
