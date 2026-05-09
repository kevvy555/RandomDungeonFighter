using System;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

/// <summary>
/// Axis-aligned box overlap resolution: separates two AABBs by the minimum penetration axis.
/// </summary>
public static class AabbSeparation2D
{
    /// <summary>
    /// Resolves overlap between two axis-aligned boxes centered at (ax,ay) and (bx,by)
    /// with half-extents (ahw,ahd) and (bhw,bhd). Movement is split per <paramref name="moveShareA"/>:
    /// A receives that fraction of the correction along the chosen axis, B receives the rest.
    /// </summary>
    /// <param name="moveShareA">Fraction of the separation distance applied to A (0 = only B moves, 0.5 = equal push, 1 = only A moves).</param>
    public static void ResolveInterpenetration(
        ref float ax, ref float ay, float ahw, float ahd,
        ref float bx, ref float by, float bhw, float bhd,
        float moveShareA)
    {
        var dx = bx - ax;
        var dy = by - ay;
        var ox = ahw + bhw - MathF.Abs(dx);
        var oy = ahd + bhd - MathF.Abs(dy);
        if (ox <= 0f || oy <= 0f)
            return;

        if (ox < oy)
        {
            var sign = dx >= 0f ? 1f : -1f;
            if (MathF.Abs(dx) < 1e-6f)
                sign = 1f;
            var movA = ox * moveShareA;
            var movB = ox * (1f - moveShareA);
            ax -= sign * movA;
            bx += sign * movB;
        }
        else
        {
            var sign = dy >= 0f ? 1f : -1f;
            if (MathF.Abs(dy) < 1e-6f)
                sign = 1f;
            var movA = oy * moveShareA;
            var movB = oy * (1f - moveShareA);
            ay -= sign * movA;
            by += sign * movB;
        }
    }

    public static bool Intersects(
        float ax, float ay, float ahw, float ahd,
        float bx, float by, float bhw, float bhd)
    {
        var dx = MathF.Abs(bx - ax);
        var dy = MathF.Abs(by - ay);
        return dx < ahw + bhw + 1e-6f && dy < ahd + bhd + 1e-6f;
    }
}
