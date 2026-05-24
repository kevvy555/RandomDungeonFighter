using System;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Floor drop screen layout helpers extracted from <see cref="FloorDropRenderer"/>.
/// </summary>
public static class FloorDropDrawPolicy
{
    public const int SplatMaskSize = 48;
    public const int SplatVariants = 8;

    public static int HashChunkSeed(float x, float y)
    {
        unchecked
        {
            var hx = (int)(x * 1000f);
            var hy = (int)(y * 1000f);
            return hx * 374761393 + hy * 668265263 + 17;
        }
    }

    public static int ResolveSplatMaskIndex(float chunkX, float chunkY, int variantCount)
    {
        if (variantCount <= 0)
            return 0;
        return Math.Abs(HashChunkSeed(chunkX, chunkY)) % variantCount;
    }
}
