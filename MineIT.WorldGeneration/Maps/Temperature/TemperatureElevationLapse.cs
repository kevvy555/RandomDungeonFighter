namespace MineIT.WorldGeneration.Maps.Temperature;

/// <summary>
/// Owns the elevation lapse formula shared by temperature evaluation, regional (sea-level)
/// reconstruction, and orographic snowline (Option A: freeze-from-lapse).
/// </summary>
public static class TemperatureElevationLapse
{
    public const double LapseRateCPerKm = 6d;
    public const double MinElevationModifierC = -80d;
    public const double MaxElevationModifierC = 20d;
    public const double DefaultFreezePointC = 0d;

    public static double ComputeElevationModifier(
        double climateElevationMeters,
        double elevationCoolingStrength)
    {
        var elevationModifier =
            -(climateElevationMeters / 1000d)
            * LapseRateCPerKm
            * elevationCoolingStrength;
        return Math.Clamp(elevationModifier, MinElevationModifierC, MaxElevationModifierC);
    }

    /// <summary>
    /// Reconstructs temperature as if sampled at sea level, holding latitude/noise/volcanic terms fixed.
    /// </summary>
    public static double ResolveRegionalTemperatureC(
        double localTemperatureC,
        double localElevationModifierC,
        double seaLevelMeters,
        double elevationCoolingStrength)
    {
        var seaLevelModifier = ComputeElevationModifier(seaLevelMeters, elevationCoolingStrength);
        return localTemperatureC - localElevationModifierC + seaLevelModifier;
    }

    public static bool IsAtOrAboveOrographicSnowline(
        double regionalTemperatureC,
        double localTemperatureC,
        double freezePointC = DefaultFreezePointC) =>
        regionalTemperatureC > freezePointC && localTemperatureC <= freezePointC;

    /// <summary>
    /// Height above sea where local temperature reaches the freeze point, given regional °C
    /// and cooling strength. Returns 0 when regional is already at/below freeze; positive infinity
    /// when cooling strength is non-positive.
    /// </summary>
    public static double ResolveFreezeHeightAboveSeaMeters(
        double regionalTemperatureC,
        double elevationCoolingStrength,
        double freezePointC = DefaultFreezePointC)
    {
        if (regionalTemperatureC <= freezePointC)
            return 0d;

        if (elevationCoolingStrength <= 0d)
            return double.PositiveInfinity;

        var deltaC = regionalTemperatureC - freezePointC;
        return (deltaC / (LapseRateCPerKm * elevationCoolingStrength)) * 1000d;
    }
}
