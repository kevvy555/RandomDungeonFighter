using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities;

/// <summary>
/// Resolves part width/height/depth in metres for layout, bounds, and rendering.
/// Uses instance extents when present; falls back to <see cref="PartDef"/> library defaults
/// (same rule as the crafting canvas).
/// </summary>
public static class ItemPartDisplayExtents
{
    private const double Epsilon = 1e-6;

    public static (double Width, double Height, double Depth) ResolveMetres(
        ItemPartComponent part,
        IDefinitionStore? defs)
    {
        var width = part.Width;
        var height = part.Height;
        var depth = part.Depth;

        if (defs is not null && defs.TryGetPart(part.DefinitionId, out var def))
        {
            if (width < Epsilon)
                width = def.DefaultWidth;
            if (height < Epsilon)
                height = def.DefaultHeight;
            if (depth < Epsilon)
                depth = def.DefaultDepth;
        }

        return (width, height, depth);
    }
}
