using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Shared procedural shape generator for chunk splats and erosion stamps.
/// Produces deterministic alpha masks where 0 = empty, 255 = filled.
/// </summary>
internal static class ProceduralSplatMaskFactory
{
    public static byte[][] BuildAlphaMasks(int maskSize, int variants, int seedBase = 0xDEAD)
    {
        if (maskSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(maskSize));
        if (variants <= 0)
            throw new ArgumentOutOfRangeException(nameof(variants));

        var masks = new byte[variants][];
        for (var v = 0; v < variants; v++)
        {
            var data = new byte[maskSize * maskSize];
            var rng = new System.Random(seedBase + v * 7919);

            var center = maskSize / 2f;
            var halfSize = center * 0.8f;
            var splatCount = 5 + rng.Next(4);

            for (var s = 0; s < splatCount; s++)
            {
                var ox = (float)(rng.NextDouble() * 2 - 1) * halfSize;
                var oy = (float)(rng.NextDouble() * 2 - 1) * halfSize;
                var clusterCount = 2 + rng.Next(3);
                var blobRadius = maskSize * 0.15f;

                for (var j = 0; j < clusterCount; j++)
                {
                    var blobOx = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                    var blobOy = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                    var blobW = blobRadius + (float)rng.NextDouble() * blobRadius;
                    var blobH = blobRadius + (float)rng.NextDouble() * blobRadius;
                    var cx = center + ox + blobOx;
                    var cy = center + oy + blobOy;

                    for (var py = 0; py < maskSize; py++)
                    for (var px = 0; px < maskSize; px++)
                    {
                        var dx = (px - cx) / blobW;
                        var dy = (py - cy) / blobH;
                        if (dx * dx + dy * dy <= 1f)
                            data[py * maskSize + px] = 255;
                    }
                }
            }

            masks[v] = data;
        }

        return masks;
    }
}