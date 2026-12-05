namespace MineIT.WorldGeneration.SolarSystem;

public static class OrbitZone
{
    public const double OuterOrbitCapAu = 50d;
    private const double StellarFluxConstant = 278d;
    private const double HotTemperatureK = 323.15d;
    private const double ColdTemperatureK = 193.15d;
    private const double FrostTemperatureK = 150.15d;

    public static OrbitZoneBounds ComputeBounds(double luminositySolarUnits) =>
        new(
            InnerAu: Math.Sqrt(luminositySolarUnits * StellarFluxConstant / HotTemperatureK),
            OuterAu: Math.Sqrt(luminositySolarUnits * StellarFluxConstant / ColdTemperatureK),
            FrostLineAu: Math.Sqrt(luminositySolarUnits * StellarFluxConstant / FrostTemperatureK));

    public static bool HasHabitableZone(OrbitZoneBounds bounds) =>
        bounds.OuterAu > bounds.InnerAu && bounds.OuterAu < OuterOrbitCapAu;

    public static string Classify(double orbitDistanceAu, OrbitZoneBounds bounds)
    {
        if (orbitDistanceAu < bounds.InnerAu)
            return "Inner";

        if (orbitDistanceAu <= bounds.OuterAu)
            return "Habitable";

        if (orbitDistanceAu < bounds.FrostLineAu)
            return "Outer";

        return "Frozen";
    }

    public static double OrbitalPeriodDays(double orbitDistanceAu, double luminositySolarUnits) =>
        365.25d * Math.Pow(orbitDistanceAu, 1.5d) / Math.Sqrt(luminositySolarUnits);
}

public readonly record struct OrbitZoneBounds(
    double InnerAu,
    double OuterAu,
    double FrostLineAu);
