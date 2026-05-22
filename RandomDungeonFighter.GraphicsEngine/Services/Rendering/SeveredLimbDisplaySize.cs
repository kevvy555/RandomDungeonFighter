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
    public static float ComputeDrawPixels(
        BodyPartType partType,
        float tileSizePx,
        float creatureSpriteScale = 1f,
        IDefinitionStore? definitionStore = null,
        DefinitionId? partDefinitionId = null,
        double? widthMetres = null,
        double? heightMetres = null) =>
        FloorDropDisplayMetrics.ComputeBodyPartDrawPixels(
            partType,
            tileSizePx,
            creatureSpriteScale,
            widthMetres,
            heightMetres,
            definitionStore,
            partDefinitionId);
}
