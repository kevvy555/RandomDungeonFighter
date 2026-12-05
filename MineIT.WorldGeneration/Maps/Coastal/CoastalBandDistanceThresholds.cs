namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class CoastalBandDistanceThresholds
{
    public const double EarthReferenceRadiusMeters = 6_371_000d;

    // Seaward km from shoreline (Earth baseline).
    public const double IntertidalMaxKilometers = 2d;
    public const double NearshoreWaterMaxKilometers = 100d;
    public const double ContinentalShelfMaxKilometers = 500d;
    public const double ShelfBreakMaxKilometers = 750d;
    public const double ContinentalSlopeMaxKilometers = 2_000d;
    public const double AbyssalPlainMaxKilometers = 5_000d;

    // Inland km from shoreline (Earth baseline).
    public const double DryBeachMinKilometers = 2d;
    public const double DryBeachMaxKilometers = 3d;
    public const double BackshoreMaxKilometers = 5d;
    public const double CoastalBacklandMaxKilometers = 25d;
    public const double CoastalFlatMaxKilometers = 100d;
    public const double InlandTransitionMaxKilometers = 300d;
    public const double InlandMaxKilometers = 1_000d;

    public static double ComputeScale(double radiusMeters) =>
        radiusMeters / EarthReferenceRadiusMeters;

    public static double ScaleKilometers(double baselineKilometers, double radiusMeters) =>
        baselineKilometers * ComputeScale(radiusMeters);
}
