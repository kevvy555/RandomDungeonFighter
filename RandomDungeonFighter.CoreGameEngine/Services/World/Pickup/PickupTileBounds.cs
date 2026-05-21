using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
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

    /// <summary>Legacy fallback draw size in pixels when item metrics are unavailable.</summary>
    public const float PlacedItemFallbackDrawPixels = 24f;

    public static LocalTileBounds ForPlacedItem(float localX, float localY, float halfExtentTiles) =>
        LocalTileBounds.FromUniformHalfExtent(
            localX,
            localY,
            Math.Max(halfExtentTiles, FloorDropDisplayMetrics.MinHalfExtentTiles));

    public static LocalTileBounds ForBodyPart(float localX, float localY, float halfExtentTiles) =>
        ForPlacedItem(localX, localY, halfExtentTiles);

    public static LocalTileBounds ForCorpse(float localX, float localY, float tileSizePx, float creatureSpriteScale)
    {
        var bodyPx = tileSizePx * creatureSpriteScale;
        var halfTiles = (bodyPx * 0.5f) / tileSizePx;
        return LocalTileBounds.FromUniformHalfExtent(localX, localY, halfTiles);
    }

    /// <summary>
    /// Max Chebyshev distance (tiles) from player to corpse centre for loot interaction.
    /// Matches adjacent-tile rules used elsewhere (including diagonals).
    /// </summary>
    public const float CorpseLootMaxChebyshevTiles = 1f;

    /// <summary>
    /// True when the player (segment-local) and corpse (world tile coords, same as <see cref="Creatures.Monsters.MonsterInstance"/>)
    /// are within <see cref="CorpseLootMaxChebyshevTiles"/> Chebyshev distance.
    /// </summary>
    public static bool IsPlayerWithinCorpseLootRange(
        float playerSegmentLocalX,
        float playerSegmentLocalY,
        float corpseWorldTileX,
        float corpseWorldTileY,
        long playerSegmentX,
        long playerSegmentY,
        int segmentSizeTiles,
        float maxChebyshevTiles = CorpseLootMaxChebyshevTiles)
    {
        var playerWorldX = playerSegmentLocalX + playerSegmentX * segmentSizeTiles;
        var playerWorldY = playerSegmentLocalY + playerSegmentY * segmentSizeTiles;
        return MathF.Abs(corpseWorldTileX - playerWorldX) <= maxChebyshevTiles
            && MathF.Abs(corpseWorldTileY - playerWorldY) <= maxChebyshevTiles;
    }

    /// <summary>
    /// Converts corpse world tile coords to the same view-local space used by
    /// <c>DungeonTileRenderer</c> and floor click hit tests.
    /// </summary>
    public static (float ViewLocalX, float ViewLocalY) CorpseViewLocalPosition(
        float corpseWorldTileX,
        float corpseWorldTileY,
        long playerSegX,
        long playerSegY,
        int segmentSizeTiles) =>
        (corpseWorldTileX - playerSegX * segmentSizeTiles,
            corpseWorldTileY - playerSegY * segmentSizeTiles);
}
