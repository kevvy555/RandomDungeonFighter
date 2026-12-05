using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

using TerrainMasks = GraphicsEngineTuning.Rendering.TerrainMasks;

/// <summary>
/// Resolves the geometry-driven overlay mask factors (beach, slope-rock, mountain-top snow)
/// for the single-layer terrain splat. Computed identically for the GPU packing and the CPU mirror
/// so baked and rendered colors match.
/// </summary>
public static class TerrainSurfaceMaskFactors
{
    public static float ResolveSlopeFactor(SurfaceSample sample) =>
        Smoothstep(TerrainMasks.SlopeRockStart, TerrainMasks.SlopeRockFull, (float)sample.Slope);

    public static float ResolveSnowFactor(SurfaceSample sample)
    {
        if (sample.Biome == SurfaceBiome.SnowPlain)
            return 0f;

        // Submerged lake beds are forced to BarrenRock; do not paint mountain-top snow over them.
        if (sample.Landform == SurfaceLandform.Lake
            || (sample.WaterBodyKind == SurfaceWaterBodyKind.Lake && sample.WaterDepthMeters > 0d))
            return 0f;

        // Option A: mountain-top snow overlay must match freeze-from-lapse (not elevation alone).
        if (!TemperatureElevationLapse.IsAtOrAboveOrographicSnowline(
                sample.RegionalTemperatureC,
                sample.TemperatureC))
            return 0f;

        return Smoothstep(TerrainMasks.SnowElevationStart, TerrainMasks.SnowElevationFull, (float)sample.NormalizedElevation);
    }

    public static float ResolveBeachOverlayFactor(SurfaceSample sample)
    {
        if (sample.Biome == SurfaceBiome.Beach)
            return 0f;

        var bandFactor = sample.CoastalBand switch
        {
            CoastalBand.IntertidalZone or CoastalBand.DryBeach => 1f,
            CoastalBand.Backshore => TerrainMasks.BeachBackshoreWeight,
            _ => 0f,
        };

        var candidateFactor = sample.IsBeachCandidate ? 1f : 0f;
        return MathF.Max(bandFactor, candidateFactor);
    }

    private static float Smoothstep(float edge0, float edge1, float value)
    {
        if (edge1 <= edge0)
            return value >= edge1 ? 1f : 0f;

        var t = Math.Clamp((value - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
