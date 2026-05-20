using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Per-part screen layout for rendering an assembly into a target pixel size.
/// </summary>
public readonly struct PartLayoutEntry
{
    public PartLayoutEntry(
        ItemPartComponent part,
        float screenX,
        float screenY,
        float widthPx,
        float heightPx,
        float rotationDeg)
    {
        Part = part;
        ScreenX = screenX;
        ScreenY = screenY;
        WidthPx = widthPx;
        HeightPx = heightPx;
        RotationDeg = rotationDeg;
    }

    public ItemPartComponent Part { get; }
    public float ScreenX { get; }
    public float ScreenY { get; }
    public float WidthPx { get; }
    public float HeightPx { get; }
    public float RotationDeg { get; }
}

/// <summary>
/// Maps item assembly bounds (metres) into render-target pixel coordinates.
/// Matches legacy <c>ItemRenderer.RenderItem</c> layout (union AABB, per-part transforms and scales).
/// </summary>
public static class ItemAssemblyLayout
{
    public static bool TryBuildItemLayout(
        ItemInstance item,
        int targetWidth,
        int targetHeight,
        float contentPaddingFraction,
        IDefinitionStore? defs,
        out IReadOnlyList<PartLayoutEntry> entries)
    {
        entries = Array.Empty<PartLayoutEntry>();
        if (item is null || item.Parts.Count == 0 || defs is null)
            return false;

        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, defs, out var minX, out var minY, out var maxX, out var maxY))
            return false;

        var boundsW = maxX - minX;
        var boundsH = maxY - minY;
        var centreX = (minX + maxX) / 2f;
        var centreY = (minY + maxY) / 2f;
        var padded = MathF.Max(0.01f, contentPaddingFraction);
        var scale = MathF.Min(targetWidth * padded / boundsW, targetHeight * padded / boundsH);

        var halfW = targetWidth / 2f;
        var halfH = targetHeight / 2f;
        var list = new List<PartLayoutEntry>(item.Parts.Count);

        foreach (var (_, part) in item.Parts)
        {
            if (part is null)
                continue;

            var (widthMetres, heightMetres, _) = ItemPartDisplayExtents.ResolveMetres(part, defs);
            var screenX = halfW + (float)(part.Transform.X - centreX) * scale;
            var screenY = halfH + (float)(part.Transform.Y - centreY) * scale;
            var pw = MathF.Max((float)(widthMetres * part.Transform.ScaleX) * scale, 4f);
            var ph = MathF.Max((float)(heightMetres * part.Transform.ScaleY) * scale, 4f);
            list.Add(new PartLayoutEntry(part, screenX, screenY, pw, ph, (float)part.Transform.RotationDeg));
        }

        if (list.Count == 0)
            return false;

        ItemAssemblyDrawOrder.SortByCategory(list, defs);
        entries = list;
        return true;
    }

    public static bool TryBuildSinglePartLayout(
        ItemPartComponent part,
        int targetWidth,
        int targetHeight,
        float contentPaddingFraction,
        IDefinitionStore? defs,
        out PartLayoutEntry entry)
    {
        entry = default;
        if (part is null || defs is null)
            return false;

        var (widthMetres, heightMetres, _) = ItemPartDisplayExtents.ResolveMetres(part, defs);
        var pw = (float)(widthMetres * part.Transform.ScaleX);
        var ph = (float)(heightMetres * part.Transform.ScaleY);
        var padded = MathF.Max(0.01f, contentPaddingFraction);
        var scale = MathF.Min(targetWidth * padded / pw, targetHeight * padded / ph);
        pw *= scale;
        ph *= scale;

        entry = new PartLayoutEntry(
            part,
            targetWidth / 2f,
            targetHeight / 2f,
            pw,
            ph,
            (float)part.Transform.RotationDeg);
        return true;
    }
}
