using System;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Pickup hit boxes aligned with <see cref="FloorDropRenderer"/> draw sizes.
/// </summary>
internal static class FloorDropPickupBounds
{
    public static LocalTileBounds StandardDropAt(float localX, float localY) =>
        PickupTileBounds.StandardDropAt(localX, localY);

    public static LocalTileBounds ForResourceChunk(float localX, float localY, double volume) =>
        PickupTileBounds.ForResourceChunk(localX, localY, volume);

    public static LocalTileBounds ForCorpse(float localX, float localY, float tileSize, float creatureSpriteScale) =>
        PickupTileBounds.ForCorpse(localX, localY, tileSize, creatureSpriteScale);

    public static LocalTileBounds ForDroppedWeapon(
        float localX,
        float localY,
        IDefinitionStore? definitionStore,
        ItemInstance? item)
    {
        var weaponScale = item is not null
            ? HeldItemLimbDisplayScale.Compute(definitionStore, item, WorldLayoutConstants.DefinitionMetresPerWorldTile)
            : 1f;
        return LocalTileBounds.FromUniformHalfExtent(localX, localY, weaponScale * 0.5f);
    }

    public static LocalTileBounds ForPlacedItem(float localX, float localY, ItemInstance? item) =>
        PickupTileBounds.ForPlacedItem(localX, localY, FloorDropDisplayMetrics.ComputeItemPickupHalfExtentTiles(item));

    public static LocalTileBounds ForBodyPart(
        float localX,
        float localY,
        BodyPartType partType,
        float tileSize,
        float creatureSpriteScale = 1f)
    {
        var halfTiles = FloorDropDisplayMetrics.ComputeBodyPartDrawPixels(
                partType, tileSize, creatureSpriteScale)
            * 0.5f
            / Math.Max(tileSize, 1f);
        return PickupTileBounds.ForBodyPart(localX, localY, halfTiles);
    }

    public static int LimbDrawSizePx(BodyPartType partType, float tileSize, float creatureSpriteScale = 1f) =>
        (int)Math.Round(FloorDropDisplayMetrics.ComputeBodyPartDrawPixels(partType, tileSize, creatureSpriteScale));
}
