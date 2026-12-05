namespace MineIT.WorldGeneration.Planet.Profiles;

internal static partial class TerrainTuning
{
    // Ocean depth below sea level (meters, lower inclusive / upper exclusive).
    public const double NearshoreWaterMinDepthMeters = 5d;
    public const double NearshoreWaterMaxDepthMeters = 50d;
    public const double ContinentalShelfMinDepthMeters = 50d;
    public const double ContinentalShelfMaxDepthMeters = 200d;
    public const double ShelfBreakMinDepthMeters = 200d;
    public const double ShelfBreakMaxDepthMeters = 500d;
    public const double ContinentalSlopeMinDepthMeters = 500d;
    public const double ContinentalSlopeMaxDepthMeters = 2_000d;
    public const double AbyssalPlainMinDepthMeters = 2_000d;
    public const double AbyssalPlainMaxDepthMeters = 6_000d;
    public const double DeepOceanMinDepthMeters = 6_000d;

    // Coast realm elevation relative to sea level (meters ASL).
    public const double IntertidalMinElevationMeters = -5d;
    public const double IntertidalMaxElevationMeters = 5d;
    public const double DryBeachMinElevationMeters = 5d;
    public const double DryBeachMaxElevationMeters = 10d;

    // Inland realm elevation relative to sea level (meters ASL).
    public const double BackshoreMinElevationMeters = 10d;
    public const double BackshoreMaxElevationMeters = 20d;
    public const double CoastalBacklandMinElevationMeters = 20d;
    public const double CoastalBacklandMaxElevationMeters = 50d;
    public const double CoastalFlatMinElevationMeters = 50d;
    public const double CoastalFlatMaxElevationMeters = 100d;
    public const double InlandTransitionMinElevationMeters = 100d;
    public const double InlandTransitionMaxElevationMeters = 250d;
    public const double InlandMinElevationMeters = 250d;
    public const double InlandMaxElevationMeters = 500d;
    public const double DeepInlandMinElevationMeters = 500d;

    /// <summary>Macro shelf within this distance of sea level counts as ocean-adjacent for Coast realm.</summary>
    public const double MacroMarginAdjacencyMeters = 120d;
}
