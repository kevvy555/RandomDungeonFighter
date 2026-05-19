namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Axis-aligned bounds in segment-local tile coordinates (center + half-extents).
/// </summary>
public readonly struct LocalTileBounds
{
    public float CenterX { get; }
    public float CenterY { get; }
    public float HalfWidth { get; }
    public float HalfHeight { get; }

    public LocalTileBounds(float centerX, float centerY, float halfWidth, float halfHeight)
    {
        CenterX = centerX;
        CenterY = centerY;
        HalfWidth = halfWidth;
        HalfHeight = halfHeight;
    }

    public bool Contains(float clickX, float clickY) =>
        clickX >= CenterX - HalfWidth
        && clickX <= CenterX + HalfWidth
        && clickY >= CenterY - HalfHeight
        && clickY <= CenterY + HalfHeight;

    public static LocalTileBounds FromCenter(float centerX, float centerY, float halfWidth, float halfHeight) =>
        new(centerX, centerY, halfWidth, halfHeight);

    public static LocalTileBounds FromUniformHalfExtent(float centerX, float centerY, float halfExtent) =>
        new(centerX, centerY, halfExtent, halfExtent);

    /// <summary>Converts a square draw size in pixels to half-extents in tile units.</summary>
    public static LocalTileBounds FromPixelDrawSize(float centerX, float centerY, float drawSizePx, float tileSize)
    {
        var halfTiles = (drawSizePx * 0.5f) / tileSize;
        return FromUniformHalfExtent(centerX, centerY, halfTiles);
    }
}
