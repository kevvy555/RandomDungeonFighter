using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Pixel-space mapping from absolute world tile coordinates to screen, matching
/// dungeon draw origin: <c>renderOrigin + (worldTile - segmentOriginTiles) * tileSize</c>.
/// </summary>
internal static class DungeonTileScreenMath
{
    public static Vector2 WorldTileToScreenPixel(
        float worldTileX,
        float worldTileY,
        long segmentIndexX,
        long segmentIndexY,
        int segmentSizeTiles,
        float tileSizePixels,
        Vector2 renderOriginPixels)
    {
        var segXOffset = (float)(segmentIndexX * (long)segmentSizeTiles);
        var segYOffset = (float)(segmentIndexY * (long)segmentSizeTiles);
        return new Vector2(
            renderOriginPixels.X + (worldTileX - segXOffset) * tileSizePixels,
            renderOriginPixels.Y + (worldTileY - segYOffset) * tileSizePixels);
    }
}
