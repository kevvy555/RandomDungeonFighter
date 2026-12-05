using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

internal static class SurfaceHydrosphereMapper
{
    private const double ShallowOceanMaxDepthMeters = 50d;

    public static SurfaceHydrosphere Map(
        SurfaceWaterBodyKind waterBodyKind,
        SurfaceWaterbodyType waterbodyType,
        SurfaceLiquidKind liquidKind,
        SurfaceLiquidPhase liquidPhase,
        double waterDepthMeters,
        double temperatureC)
    {
        if (waterDepthMeters > ShallowOceanMaxDepthMeters
            && waterBodyKind == SurfaceWaterBodyKind.Ocean)
            return SurfaceHydrosphere.Ocean;

        if (waterDepthMeters > TerrainTuning.DeepWaterDepthMeters
            && waterBodyKind == SurfaceWaterBodyKind.Lake)
        {
            if (waterbodyType == SurfaceWaterbodyType.SaltLake)
                return SurfaceHydrosphere.Brine;

            return SurfaceHydrosphere.Lake;
        }

        if (waterbodyType == SurfaceWaterbodyType.SaltLake)
            return SurfaceHydrosphere.Brine;

        if (liquidKind == SurfaceLiquidKind.FreshWater && liquidPhase == SurfaceLiquidPhase.Liquid)
            return SurfaceHydrosphere.FreshWater;

        if (liquidPhase == SurfaceLiquidPhase.FrozenSolid
            && (liquidKind == SurfaceLiquidKind.FrozenWaterIce || temperatureC < 0d))
            return SurfaceHydrosphere.FrozenWater;

        if (waterDepthMeters > TerrainTuning.DeepWaterDepthMeters
            && waterBodyKind == SurfaceWaterBodyKind.Ocean)
            return SurfaceHydrosphere.Ocean;

        if (liquidKind is SurfaceLiquidKind.Lava or SurfaceLiquidKind.Acid or SurfaceLiquidKind.ToxicChemical)
            return SurfaceHydrosphere.MineralRichWater;

        if (waterBodyKind == SurfaceWaterBodyKind.Ocean)
            return SurfaceHydrosphere.Saltwater;

        return SurfaceHydrosphere.None;
    }
}
