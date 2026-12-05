namespace MineIT.WorldGeneration.Planet.Profiles;

internal static class LandmassCoherenceMapping
{
    /// <summary>
    /// Exponential growth factor for continental wavelength vs coherence.
    /// At coherence 0.95 yields ~15.5× baseline (~5,600 km at Earth demo scale).
    /// </summary>
    public const double ContinentalWavelengthGrowthFactor = 18d;

    public static int ComputeContinentalShelfOctaves(float landmassCoherence) =>
        (int)Math.Round(
            Lerp(4d, 1d, landmassCoherence),
            MidpointRounding.AwayFromZero);

    public static double ComputeContinentalShelfPersistence(float landmassCoherence) =>
        Lerp(0.52d, 0.28d, landmassCoherence);

    public static double ComputeContinentalWavelengthScale(float landmassCoherence) =>
        Math.Pow(ContinentalWavelengthGrowthFactor, Math.Clamp(landmassCoherence, 0f, 1f));

    public static double ComputeDomainWarpDistanceScale(float landmassCoherence) =>
        Lerp(1.0d, 1.35d, landmassCoherence);

    private static double Lerp(double min, double max, float t) =>
        min + ((max - min) * Math.Clamp(t, 0f, 1f));
}
