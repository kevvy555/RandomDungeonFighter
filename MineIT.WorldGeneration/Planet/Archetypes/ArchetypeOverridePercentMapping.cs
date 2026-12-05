namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class ArchetypeOverridePercentMapping
{
    public const double MinSystemAgeGa = 0.1d;

    public const double MaxSystemAgeGa = 13.0d;

    public const double MinRadiusKm = 500d;

    public const double MaxRadiusKm = 12_000d;

    public static float ToArchetypeScalar(int percent) =>
        ValidatePercent(percent);

    public static double ToSystemAgeGa(int percent) =>
        Lerp(MinSystemAgeGa, MaxSystemAgeGa, ValidatePercent(percent) / 100f);

    public static double ToRadiusKm(int percent) =>
        Lerp(MinRadiusKm, MaxRadiusKm, ValidatePercent(percent) / 100f);

    public static int RadiusKmToPercent(double radiusKm)
    {
        var span = MaxRadiusKm - MinRadiusKm;
        if (span <= 0d)
            return 50;

        var normalized = (radiusKm - MinRadiusKm) / span;
        return PercentFromNormalized(normalized);
    }

    public static int SystemAgeGaToPercent(double systemAgeGa)
    {
        var span = MaxSystemAgeGa - MinSystemAgeGa;
        if (span <= 0d)
            return 50;

        var normalized = (systemAgeGa - MinSystemAgeGa) / span;
        return PercentFromNormalized(normalized);
    }

    private static int PercentFromNormalized(double normalized)
    {
        var percent = (int)Math.Round(Math.Clamp(normalized, 0d, 1d) * 100d);
        return SnapToStep(percent);
    }

    private static int SnapToStep(int percent)
    {
        var steps = new[] { 0, 20, 40, 60, 80, 100 };
        return steps.OrderBy(step => Math.Abs(step - percent)).First();
    }

    private static float ValidatePercent(int percent)
    {
        if (percent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "Percent must be between 0 and 100.");

        return percent;
    }

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));
}
