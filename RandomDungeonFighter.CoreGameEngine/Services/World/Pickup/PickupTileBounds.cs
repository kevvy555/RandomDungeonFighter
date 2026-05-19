using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Engine-agnostic pickup hit boxes aligned with floor-drop draw sizes.
/// </summary>
public static class PickupTileBounds
{
    /// <summary>Half-extent for standard 0.5-tile floor drops (parts, key fallback).</summary>
    public const float StandardDropHalfExtentTiles = 0.25f;

    public static LocalTileBounds StandardDropAt(float localX, float localY) =>
        LocalTileBounds.FromUniformHalfExtent(localX, localY, StandardDropHalfExtentTiles);

    public static LocalTileBounds ForResourceChunk(float localX, float localY, double volume)
    {
        var sideMetres = System.Math.Cbrt(System.Math.Max(0.0, volume));
        var half = (float)(0.5 * sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile);
        const float minHalf = 0.01f;
        return LocalTileBounds.FromUniformHalfExtent(localX, localY, System.Math.Max(half, minHalf));
    }

    public const float PlacedItemDrawPixels = 24f;

    public static LocalTileBounds ForPlacedItem(float localX, float localY, float tileSizePx) =>
        LocalTileBounds.FromPixelDrawSize(localX, localY, PlacedItemDrawPixels, tileSizePx);

    public static LocalTileBounds ForCorpse(float localX, float localY, float tileSizePx, float creatureSpriteScale)
    {
        var bodyPx = tileSizePx * creatureSpriteScale;
        var halfTiles = (bodyPx * 0.5f) / tileSizePx;
        return LocalTileBounds.FromUniformHalfExtent(localX, localY, halfTiles);
    }
}
