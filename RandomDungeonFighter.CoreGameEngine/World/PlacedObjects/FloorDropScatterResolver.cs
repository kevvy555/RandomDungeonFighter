using System;

namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Random walkable scatter around a drop origin (same algorithm as mining resource chunks).
/// </summary>
public static class FloorDropScatterResolver
{
    public const float BaseRadiusTiles = 1.5f;
    public const float RadiusMinFactor = 0.75f;
    public const float RadiusMaxFactor = 1.25f;
    public const float MaxRadiusTiles = BaseRadiusTiles * RadiusMaxFactor;
    public const int DefaultMaxAttempts = 32;
    public const float TileCenterJitter = 0.1f;

    /// <summary>
    /// Picks a random point in a disk around <paramref name="originX"/>/<paramref name="originY"/>,
    /// preferring tiles where <paramref name="isWalkableWorldTile"/> returns true.
    /// </summary>
    public static (float X, float Y) ScatterAroundOrigin(
        Random rng,
        float originX,
        float originY,
        Func<float, float, bool> isWalkableWorldTile,
        int? maxAttemptsOverride = null)
    {
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(isWalkableWorldTile);

        var radius = BaseRadiusTiles * (
            RadiusMinFactor
            + (float)rng.NextDouble() * (RadiusMaxFactor - RadiusMinFactor));

        var maxAttempts = maxAttemptsOverride ?? DefaultMaxAttempts;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var angle = (float)(rng.NextDouble() * Math.PI * 2.0);
            var distance = MathF.Sqrt((float)rng.NextDouble()) * radius;
            var x = originX + MathF.Cos(angle) * distance;
            var y = originY + MathF.Sin(angle) * distance;
            if (isWalkableWorldTile(x, y))
                return (x, y);
        }

        var originTileX = (long)Math.Floor(originX);
        var originTileY = (long)Math.Floor(originY);
        if (isWalkableWorldTile(originTileX + 0.5f, originTileY + 0.5f))
        {
            var jitter = TileCenterJitter;
            return (
                originTileX + 0.5f + ((float)rng.NextDouble() * 2f - 1f) * jitter,
                originTileY + 0.5f + ((float)rng.NextDouble() * 2f - 1f) * jitter);
        }

        return (originX, originY);
    }
}
