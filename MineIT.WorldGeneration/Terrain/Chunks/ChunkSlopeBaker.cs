using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Chunks;

/// <summary>
/// Rule 7C — bakes authoritative chunk-grid slope from neighboring vertex heights after <see cref="IPlanetSurfaceSampler.SampleGrid"/>.
/// </summary>
internal static class ChunkSlopeBaker
{
    public static void Bake(SurfaceSample[] grid, int width, int height, double spacingMeters)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (width < 1 || height < 1)
            throw new ArgumentOutOfRangeException(nameof(width), "Grid width and height must be at least 1.");

        var expectedLength = checked(width * height);
        if (grid.Length != expectedLength)
            throw new ArgumentException($"Grid length {grid.Length} does not match {width}x{height}.", nameof(grid));

        if (spacingMeters <= 0d)
            return;

        for (var z = 0; z < height; z++)
        {
            for (var x = 0; x < width; x++)
            {
                var index = (z * width) + x;
                var sample = grid[index];
                if (sample.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters)
                {
                    grid[index] = sample with { Slope = 0d };
                    continue;
                }

                var slope = SurfaceSlopeKernel.ComputeCentralDifference(
                    GetHeightMeters(grid, width, height, x - 1, z),
                    GetHeightMeters(grid, width, height, x + 1, z),
                    GetHeightMeters(grid, width, height, x, z - 1),
                    GetHeightMeters(grid, width, height, x, z + 1),
                    spacingMeters);

                grid[index] = sample with { Slope = slope };
            }
        }
    }

    private static double GetHeightMeters(SurfaceSample[] grid, int width, int height, int x, int z)
    {
        x = Math.Clamp(x, 0, width - 1);
        z = Math.Clamp(z, 0, height - 1);
        return grid[(z * width) + x].HeightMeters;
    }
}
