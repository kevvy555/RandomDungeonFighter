namespace MineIT.WorldGeneration.Terrain.Hydrology;

internal static class WaterbodySizeScaling
{
    private const double RockyPlanetRadiusMinKm = 500d;
    private const double RockyPlanetRadiusMaxKm = 12_000d;
    private const double SizeScaleMin = 0.88d;
    private const double SizeScaleMax = 1.12d;
    private const double CapFractionMin = 0.0012d;
    private const double CapFractionMax = 0.0028d;

    public static double ComputeSizeNorm(double radiusKm) =>
        Math.Clamp((radiusKm - RockyPlanetRadiusMinKm) / (RockyPlanetRadiusMaxKm - RockyPlanetRadiusMinKm), 0d, 1d);

    public static double ComputeWaterbodySizeScale(double radiusKm)
    {
        var sizeNorm = ComputeSizeNorm(radiusKm);
        return SizeScaleMin + ((SizeScaleMax - SizeScaleMin) * sizeNorm);
    }

    public static double ComputeMaxMajorRadiusCap(double radiusMeters, double radiusKm)
    {
        var sizeNorm = ComputeSizeNorm(radiusKm);
        var capFraction = CapFractionMin + ((CapFractionMax - CapFractionMin) * sizeNorm);
        return radiusMeters * capFraction;
    }

    public static double ApplySoftBounds(
        double rolledMajorRadius,
        double bandMin,
        double radiusMeters,
        double radiusKm)
    {
        var scaled = rolledMajorRadius * ComputeWaterbodySizeScale(radiusKm);
        var cap = ComputeMaxMajorRadiusCap(radiusMeters, radiusKm);
        return Math.Max(bandMin, Math.Min(scaled, cap));
    }
}
