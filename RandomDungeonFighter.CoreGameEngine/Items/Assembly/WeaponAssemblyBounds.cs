using System;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Axis-aligned bounds of an assembled item in item space (metres): each part's
/// <see cref="Physical.PhysicalBase.Width"/> / <c>Height</c> (canonical copy of part-library extents) with instance scale.
/// </summary>
public static class WeaponAssemblyBounds
{
    /// <summary>
    /// Union of per-part axis-aligned boxes in metres: center each part's transform with
    /// half-extents from <see cref="Physical.PhysicalBase.Width"/> / <c>Height</c> and instance scale.
    /// </summary>
    public static bool TryGetUnionAabbPx(
        ItemInstance? item,
        out float minX,
        out float minY,
        out float maxX,
        out float maxY)
    {
        minX = minY = maxX = maxY = 0f;
        if (item is null || item.Parts.Count == 0)
            return false;

        var hasAny = false;
        var minXv = float.MaxValue;
        var minYv = float.MaxValue;
        var maxXv = float.MinValue;
        var maxYv = float.MinValue;

        foreach (var part in item.Parts.Values)
        {
            var cx = (float)part.Transform.X;
            var cy = (float)part.Transform.Y;
            var hw = (float)(Math.Abs(part.Width * part.Transform.ScaleX) * 0.5);
            var hh = (float)(Math.Abs(part.Height * part.Transform.ScaleY) * 0.5);

            minXv = MathF.Min(minXv, cx - hw);
            minYv = MathF.Min(minYv, cy - hh);
            maxXv = MathF.Max(maxXv, cx + hw);
            maxYv = MathF.Max(maxYv, cy + hh);
            hasAny = true;
        }

        if (!hasAny || minXv >= maxXv || minYv >= maxYv)
            return false;

        minX = minXv;
        minY = minYv;
        maxX = maxXv;
        maxY = maxYv;
        return true;
    }

    /// <summary>Largest axis of the union AABB, in metres.</summary>
    public static float GetLargestSpanPx(float minX, float minY, float maxX, float maxY)
    {
        var w = maxX - minX;
        var h = maxY - minY;
        return MathF.Max(w, h);
    }
}
