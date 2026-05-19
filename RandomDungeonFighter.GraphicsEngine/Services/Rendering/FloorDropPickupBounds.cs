using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Pickup hit boxes aligned with <see cref="FloorDropRenderer"/> draw sizes.
/// </summary>
internal static class FloorDropPickupBounds
{
    public const float PlacedItemDrawPixels = PickupTileBounds.PlacedItemDrawPixels;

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

    public static LocalTileBounds ForLimb(float localX, float localY, float drawSizePx, float tileSize) =>
        LocalTileBounds.FromPixelDrawSize(localX, localY, drawSizePx, tileSize);

    public static LocalTileBounds ForPlacedItem(float localX, float localY, float tileSize) =>
        PickupTileBounds.ForPlacedItem(localX, localY, tileSize);

    public static float LimbDrawSizePx(BodyPartType partType, float sceneLimbDrawSize) =>
        sceneLimbDrawSize > 0f ? sceneLimbDrawSize : SeveredLimbManager.PartTypeToSize(partType);
}
