using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Layout helpers for assembled weapons: union AABB centre (same frame as item render-target layout)
/// and primary grip position in item space (metres), for combat hitboxes and held-item pivot.
/// </summary>
public static class WeaponAssemblyLayout
{
    /// <summary>Union AABB centre in item assembly metres; matches <c>ItemRenderer.RenderItem</c> centreing.</summary>
    public static bool TryGetUnionCentreMetres(
        ItemInstance item,
        IDefinitionStore? defs,
        out double centreX,
        out double centreY)
    {
        centreX = centreY = 0;
        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, defs, out var minX, out var minY, out var maxX, out var maxY))
            return false;
        centreX = (minX + maxX) * 0.5;
        centreY = (minY + maxY) * 0.5;
        return true;
    }

    /// <summary>
    /// Primary grip position in item assembly metres (same frame as <see cref="ItemPartComponent.Transform"/>).
    /// Uses the root part's <see cref="AnchorKind.Grip"/> anchors; prefers <see cref="AnchorDef.IsPrimaryGrip"/>.
    /// Fallback: union AABB bottom-centre (max Y, centre X) for vertical polearms.
    /// </summary>
    public static bool TryResolvePrimaryGripItemSpaceMetres(
        ItemInstance item,
        IDefinitionStore? defs,
        out double gripX,
        out double gripY)
    {
        gripX = gripY = 0;
        if (item.Parts.Count == 0)
            return false;

        if (!item.Parts.TryGetValue(item.RootPartId, out var root))
            return TryFallbackGripFromUnion(item, defs, out gripX, out gripY);

        if (defs is null || !defs.TryGetPart(root.DefinitionId, out var rootDef))
            return TryFallbackGripFromUnion(item, defs, out gripX, out gripY);

        AnchorDef? chosen = null;
        foreach (var a in rootDef.Anchors)
        {
            if (a.Kind != AnchorKind.Grip)
                continue;
            if (a.IsPrimaryGrip)
            {
                chosen = a;
                break;
            }
            chosen ??= a;
        }

        if (chosen is null)
            return TryFallbackGripFromUnion(item, defs, out gripX, out gripY);

        var rad = (float)(root.Transform.RotationDeg * (Math.PI / 180.0));
        var g = chosen!;
        var lx = (float)g.GripLocalXMetres;
        var ly = (float)g.GripLocalYMetres;
        RotateMetres(lx, ly, rad, out var rx, out var ry);
        gripX = root.Transform.X + rx;
        gripY = root.Transform.Y + ry;
        return true;
    }

    /// <summary>
    /// Grip position in render-target pixel space (0,0 top-left, Y down), for the same scale and union centre as item RT rendering.
    /// </summary>
    public static bool TryResolvePrimaryGripTexturePixels(
        ItemInstance item,
        IDefinitionStore? defs,
        int textureWidth,
        int textureHeight,
        out float gripPixelX,
        out float gripPixelY)
    {
        gripPixelX = gripPixelY = 0f;
        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, defs, out var minX, out var minY, out var maxX, out var maxY))
            return false;

        var boundsW = maxX - minX;
        var boundsH = maxY - minY;
        if (boundsW <= 0 || boundsH <= 0)
            return false;

        var centreX = (minX + maxX) * 0.5f;
        var centreY = (minY + maxY) * 0.5f;

        if (!TryResolvePrimaryGripItemSpaceMetres(item, defs, out var gx, out var gy))
            return false;

        const float padded = 1f;
        var scale = MathF.Min(textureWidth * padded / boundsW, textureHeight * padded / boundsH);
        var halfW = textureWidth / 2f;
        var halfH = textureHeight / 2f;
        gripPixelX = halfW + (float)((gx - centreX) * scale);
        gripPixelY = halfH + (float)((gy - centreY) * scale);
        return true;
    }

    private static bool TryFallbackGripFromUnion(
        ItemInstance item,
        IDefinitionStore? defs,
        out double gripX,
        out double gripY)
    {
        gripX = gripY = 0;
        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, defs, out var minX, out var minY, out var maxX, out var maxY))
            return false;
        gripX = (minX + maxX) * 0.5;
        gripY = maxY - Math.Max(1e-4f, (maxY - minY) * 0.02f);
        return true;
    }

    private static void RotateMetres(float lx, float ly, float rotationRad, out double ox, out double oy)
    {
        var cos = MathF.Cos(rotationRad);
        var sin = MathF.Sin(rotationRad);
        ox = lx * cos - ly * sin;
        oy = lx * sin + ly * cos;
    }

    /// <summary>Rotate item-space vector (tiles) into world offset using the same convention as creature facing (0 = up, clockwise).</summary>
    public static void RotateItemDeltaToWorldTiles(float itemDeltaTilesX, float itemDeltaTilesY, float facingRadians, out float worldDx, out float worldDy)
    {
        var cos = MathF.Cos(facingRadians);
        var sin = MathF.Sin(facingRadians);
        worldDx = itemDeltaTilesX * cos - itemDeltaTilesY * sin;
        worldDy = itemDeltaTilesX * sin + itemDeltaTilesY * cos;
    }
}
