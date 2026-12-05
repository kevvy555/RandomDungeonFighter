namespace MineIT.WorldGeneration.Terrain.Features.Basins;

/// <summary>
/// Submerged-basin rim spill connectivity (Rule 1 P0).
/// </summary>
internal static class BasinOpenOceanConnectivityResolver
{
    private const double RimSpillToleranceMeters = 2d;

    public static double ResolveMinimumBasinRimHeightMeters(PlanetDefinition planet, BasinFeature basin)
    {
        var mountainRanges = new DeterministicMountainRangeFeatureProvider(planet);
        var rimHeights = BasinPlacementSuitability.SampleBasinRimHeights(planet, mountainRanges, basin);
        return rimHeights.Count == 0 ? double.PositiveInfinity : rimHeights.Min();
    }

    public static bool IsConnectedToOpenOcean(PlanetDefinition planet, BasinFeature basin, double seaLevelMeters)
    {
        if (!OpenOceanSupportEvaluator.SupportsOpenOcean(planet))
            return false;

        var minimumRimHeight = ResolveMinimumBasinRimHeightMeters(planet, basin);
        return minimumRimHeight <= seaLevelMeters + RimSpillToleranceMeters;
    }

    public static bool IsBasinEnclosed(PlanetDefinition planet, BasinFeature basin, double seaLevelMeters) =>
        !IsConnectedToOpenOcean(planet, basin, seaLevelMeters);
}
