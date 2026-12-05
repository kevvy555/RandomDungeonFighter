using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class PlanetTesterOrbitDistanceMapping
{
    public static PlanetTesterOrbitDistanceBand DefaultBand { get; } = PlanetTesterOrbitDistanceBand.Temp;

    public static double ResolveOrbitDistanceAu(PlanetTesterOrbitDistanceBand band, double luminositySolarUnits)
    {
        var bounds = OrbitZone.ComputeBounds(luminositySolarUnits);
        return band switch
        {
            PlanetTesterOrbitDistanceBand.Inner => bounds.InnerAu * 0.55d,
            PlanetTesterOrbitDistanceBand.Near => bounds.InnerAu,
            PlanetTesterOrbitDistanceBand.Temp => Math.Sqrt(bounds.InnerAu * bounds.OuterAu),
            PlanetTesterOrbitDistanceBand.Outer => bounds.OuterAu,
            PlanetTesterOrbitDistanceBand.Distant => bounds.FrostLineAu,
            PlanetTesterOrbitDistanceBand.Fringe => Math.Min(
                bounds.FrostLineAu * 1.6d,
                OrbitZone.OuterOrbitCapAu * 0.4d),
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Unknown orbit distance band."),
        };
    }

    public static string ClassifyOrbitZone(double orbitDistanceAu, double luminositySolarUnits) =>
        OrbitZone.Classify(orbitDistanceAu, OrbitZone.ComputeBounds(luminositySolarUnits));

    public static string GetDisplayLabel(PlanetTesterOrbitDistanceBand band) =>
        band switch
        {
            PlanetTesterOrbitDistanceBand.Inner => "Inner",
            PlanetTesterOrbitDistanceBand.Near => "Near",
            PlanetTesterOrbitDistanceBand.Temp => "Temp",
            PlanetTesterOrbitDistanceBand.Outer => "Outer",
            PlanetTesterOrbitDistanceBand.Distant => "Distant",
            PlanetTesterOrbitDistanceBand.Fringe => "Fringe",
            _ => band.ToString(),
        };
}
