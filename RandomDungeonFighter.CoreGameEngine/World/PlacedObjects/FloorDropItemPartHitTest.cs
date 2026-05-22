using System;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Per-part pickup hit test for floor-dropped items in segment-local tile coordinates.
/// </summary>
public static class FloorDropItemPartHitTest
{
    /// <summary>
    /// Returns true when <paramref name="clickLocalX"/>/<paramref name="clickLocalY"/> lies inside
    /// any part axis-aligned box of <paramref name="item"/> centered at the drop tile.
    /// </summary>
    public static bool ContainsPickupTarget(
        float clickLocalX,
        float clickLocalY,
        float dropLocalX,
        float dropLocalY,
        ItemInstance? item,
        IDefinitionStore? definitionStore = null)
    {
        if (FloorDropDisplayMetrics.IsDungeonKeyItem(item))
        {
            var half = FloorDropDisplayMetrics.MinKeyPickupHalfExtentTiles;
            return Math.Abs(clickLocalX - dropLocalX) <= half
                && Math.Abs(clickLocalY - dropLocalY) <= half;
        }

        return ContainsAnyPart(clickLocalX, clickLocalY, dropLocalX, dropLocalY, item, definitionStore);
    }

    public static bool ContainsAnyPart(
        float clickLocalX,
        float clickLocalY,
        float dropLocalX,
        float dropLocalY,
        ItemInstance? item,
        IDefinitionStore? definitionStore = null)
    {
        if (item is null || item.Parts.Count == 0)
            return false;

        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, definitionStore, out var minX, out var minY, out var maxX, out var maxY))
            return false;

        var metresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var clickMetresX = (clickLocalX - dropLocalX) * metresPerTile;
        var clickMetresY = (clickLocalY - dropLocalY) * metresPerTile;

        foreach (var part in item.Parts.Values)
        {
            if (part is null)
                continue;

            if (!TryGetPartAabbMetres(part, definitionStore, out var partMinX, out var partMinY, out var partMaxX, out var partMaxY))
                continue;

            if (clickMetresX >= partMinX && clickMetresX <= partMaxX
                && clickMetresY >= partMinY && clickMetresY <= partMaxY)
                return true;
        }

        return false;
    }

    private static bool TryGetPartAabbMetres(
        ItemPartComponent part,
        IDefinitionStore? definitionStore,
        out float minX,
        out float minY,
        out float maxX,
        out float maxY)
    {
        minX = minY = maxX = maxY = 0f;
        var (widthMetres, heightMetres, _) = ItemPartDisplayExtents.ResolveMetres(part, definitionStore);
        if (widthMetres < 1e-6 && heightMetres < 1e-6)
            return false;

        var cx = (float)part.Transform.X;
        var cy = (float)part.Transform.Y;
        var hw = (float)(Math.Abs(widthMetres * part.Transform.ScaleX) * 0.5);
        var hh = (float)(Math.Abs(heightMetres * part.Transform.ScaleY) * 0.5);

        minX = cx - hw;
        minY = cy - hh;
        maxX = cx + hw;
        maxY = cy + hh;
        return minX < maxX && minY < maxY;
    }
}
