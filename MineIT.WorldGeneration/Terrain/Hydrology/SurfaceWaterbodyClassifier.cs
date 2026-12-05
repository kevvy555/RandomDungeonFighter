using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Features.Basins;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

public readonly record struct SurfaceWaterbodyClassificationRequest(
    SurfaceWaterBodyKind WaterBodyKind,
    BasinFeatureKind? DominantBasinKind,
    double DominantBasinMajorRadiusMeters,
    SurfaceLiquidKind LiquidKind,
    SurfaceBiome Biome,
    MoistureBand MoistureBand,
    double Moisture,
    double Slope,
    double WaterDepthMeters,
    double EvaporationStrength,
    PlanetTerrainProfile Profile);

internal static class SurfaceWaterbodyClassifier
{
    private const double WetlandMaxDepthMeters = 0.3d;
    private const double ShallowStandingMaxDepthMeters = 2d;
    private const double SwampMaxDepthMeters = 3d;
    private const double SaltLakeEvaporationThreshold = 0.55d;

    public static SurfaceWaterbodyType Classify(SurfaceWaterbodyClassificationRequest request)
    {
        if (request.WaterBodyKind == SurfaceWaterBodyKind.Ocean)
            return SurfaceWaterbodyType.None;

        if (request.WaterBodyKind == SurfaceWaterBodyKind.Lake
            && request.DominantBasinKind == BasinFeatureKind.Volcanic
            && request.LiquidKind != SurfaceLiquidKind.None)
        {
            return SurfaceWaterbodyType.VolcanicLake;
        }

        if (request.WaterBodyKind is SurfaceWaterBodyKind.Lake or SurfaceWaterBodyKind.FrozenBasin
            && request.DominantBasinKind == BasinFeatureKind.Cryogenic
            && request.LiquidKind != SurfaceLiquidKind.None)
        {
            return SurfaceWaterbodyType.ColdBasinLake;
        }

        if (IsSaltLakeContext(request))
            return SurfaceWaterbodyType.SaltLake;

        if (request.WaterBodyKind == SurfaceWaterBodyKind.Lake)
        {
            if (request.Biome == SurfaceBiome.Forest
                && request.WaterDepthMeters is > WetlandMaxDepthMeters and <= SwampMaxDepthMeters)
            {
                return SurfaceWaterbodyType.Swamp;
            }

            if (request.MoistureBand >= MoistureBand.Wet
                && request.WaterDepthMeters is > WetlandMaxDepthMeters and <= ShallowStandingMaxDepthMeters)
            {
                return SurfaceWaterbodyType.Marsh;
            }

            if (IsWetlandContext(request))
                return SurfaceWaterbodyType.Wetland;

            if (IsPond(request))
                return SurfaceWaterbodyType.Pond;

            return SurfaceWaterbodyType.Lake;
        }

        if (IsWetlandContext(request))
            return SurfaceWaterbodyType.Wetland;

        return SurfaceWaterbodyType.None;
    }

    private static bool IsSaltLakeContext(SurfaceWaterbodyClassificationRequest request) =>
        request.EvaporationStrength >= SaltLakeEvaporationThreshold
        && (request.WaterBodyKind == SurfaceWaterBodyKind.DryBasin
            || (request.WaterBodyKind == SurfaceWaterBodyKind.Lake && request.MoistureBand <= MoistureBand.Moderate));

    private static bool IsWetlandContext(SurfaceWaterbodyClassificationRequest request) =>
        request.MoistureBand >= MoistureBand.Wet
        && request.Slope <= TerrainTuning.MaxLowlandBasinPlacementSlope
        && request.WaterDepthMeters <= WetlandMaxDepthMeters;

    private static bool IsPond(SurfaceWaterbodyClassificationRequest request) =>
        request.WaterDepthMeters <= ShallowStandingMaxDepthMeters
        && request.DominantBasinMajorRadiusMeters > 0d
        && request.DominantBasinMajorRadiusMeters <= request.Profile.PondMaxMajorRadiusMeters;
}
