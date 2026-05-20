using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Keeps <see cref="ItemPartComponent"/> width/height/depth aligned with the part library
/// (<c>part-library.json</c> via <see cref="IDefinitionStore"/>). Instance dimensions are the
/// denormalized cache used by rendering, bounds, and combat; the library remains canonical.
/// </summary>
public static class ItemPartLibraryExtents
{
    /// <summary>
    /// For each part, if a <see cref="PartDef"/> exists, overwrites <see cref="Physical.PhysicalBase.Width"/>,
    /// <c>Height</c>, and <c>Depth</c> with <see cref="PartDef.DefaultWidth"/> / <c>DefaultHeight</c> / <c>DefaultDepth</c>.
    /// </summary>
    public static void RehydrateFromDefinitions(ItemInstance item, IDefinitionStore? defs)
    {
        if (item is null || defs is null)
            return;

        foreach (var part in item.Parts.Values)
        {
            if (part is null)
                continue;

            if (part.Width < 1e-6 || part.Height < 1e-6 || part.Depth < 1e-6)
                TryApplyCanonicalExtents(part, defs);
        }
    }

    /// <summary>
    /// When <paramref name="defs"/> contains the part definition, sets instance extents from the library.
    /// </summary>
    /// <returns><see langword="true"/> when extents were updated from definitions.</returns>
    public static bool TryApplyCanonicalExtents(ItemPartComponent part, IDefinitionStore? defs)
    {
        if (defs is null || !defs.TryGetPart(part.DefinitionId, out var def))
            return false;

        part.Width = def.DefaultWidth;
        part.Height = def.DefaultHeight;
        part.Depth = def.DefaultDepth;
        return true;
    }
}
