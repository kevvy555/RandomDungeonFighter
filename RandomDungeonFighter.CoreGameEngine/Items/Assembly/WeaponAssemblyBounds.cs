using System;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Axis-aligned bounds of an assembled item in item space (metres): each part's
/// width/height with instance scale, resolved via <see cref="ItemPartDisplayExtents"/>.
/// </summary>
public static class WeaponAssemblyBounds
{
    /// <summary>
    /// Union of per-part axis-aligned boxes in metres: center each part's transform with
    /// half-extents from resolved width/height and instance scale.
    /// </summary>
    public static bool TryGetUnionAabbPx(
        ItemInstance? item,
        out float minX,
        out float minY,
        out float maxX,
        out float maxY) =>
        TryGetUnionAabbPx(item, defs: null, out minX, out minY, out maxX, out maxY);

    /// <summary>
    /// Same as <see cref="TryGetUnionAabbPx(ItemInstance?, out float, out float, out float, out float)"/>,
    /// using <paramref name="defs"/> to fill missing instance extents from the part library.
    /// </summary>
    public static bool TryGetUnionAabbPx(
        ItemInstance? item,
        IDefinitionStore? defs,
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
            if (part is null)
                continue;

            var (widthMetres, heightMetres, _) = ItemPartDisplayExtents.ResolveMetres(part, defs);
            if (widthMetres < 1e-6 && heightMetres < 1e-6)
                continue;

            var cx = (float)part.Transform.X;
            var cy = (float)part.Transform.Y;
            var hw = (float)(Math.Abs(widthMetres * part.Transform.ScaleX) * 0.5);
            var hh = (float)(Math.Abs(heightMetres * part.Transform.ScaleY) * 0.5);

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
