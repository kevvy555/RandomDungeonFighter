using System;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Computes held-item (weapon) scale for <see cref="CreatureLimbRenderer"/> so players and
/// monsters match the same on-hand weapon size.
/// </summary>
public static class HeldItemLimbDisplayScale
{
    /// <summary>
    /// Relative weapon size vs creature torso width: <c>max(assemblyAABB width, height) / torsoWidth</c>.
    /// Assembly span and torso width are both in metres (same as part definitions / body parts).
    /// </summary>
    public static float FromAssemblySpanAndTorsoWidth(float assemblyMaxSpanPx, float torsoWidthPx)
    {
        if (torsoWidthPx < 1e-3f || assemblyMaxSpanPx <= 0f)
            return 1f;
        return assemblyMaxSpanPx / torsoWidthPx;
    }

    /// <summary>
    /// <paramref name="torsoWidthPx"/> is the live torso body part width in metres (same as <see cref="Physical.Components.BodyPartComponent"/> extents).
    /// </summary>
    /// <remarks><paramref name="definitionStore"/> is unused; union span uses part instance extents only.</remarks>
    public static float Compute(IDefinitionStore? definitionStore, ItemInstance? item, float torsoWidthPx)
    {
        _ = definitionStore;
        if (item is null || item.Parts.Count == 0)
            return 1f;

        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, out var minX, out var minY, out var maxX, out var maxY))
            return 1f;

        var span = WeaponAssemblyBounds.GetLargestSpanPx(minX, minY, maxX, maxY);
        return FromAssemblySpanAndTorsoWidth(span, torsoWidthPx);
    }
}
