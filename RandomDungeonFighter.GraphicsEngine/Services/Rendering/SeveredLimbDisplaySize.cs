using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Single source for severed-limb draw size in pixels (in-flight projectiles and floor placement).
/// </summary>
internal static class SeveredLimbDisplaySize
{
    /// <summary>Draw diameter in pixels for a body part at the given tile size.</summary>
    public static float ComputeDrawPixels(
        BodyPartType partType,
        float tileSizePx,
        IDefinitionStore? definitionStore = null,
        DefinitionId? partDefinitionId = null)
    {
        var halfTiles = FloorDropDisplayMetrics.ComputeBodyPartHalfExtentTiles(
            partType, definitionStore, partDefinitionId);
        return FloorDropDisplayMetrics.ComputeDrawPixels(halfTiles, tileSizePx);
    }
}
