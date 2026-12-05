namespace MineIT.WorldGeneration.Planet.Types;

public static class PlanetTypeShowcaseIds
{
    public const string ShowcaseSystemType = "Showcase";

    public const string PlanetIdTypeMarker = "-type-";

    public const int PlanetCount = 23;

    public static PlanetType LandingPlanetType => PlanetType.HabitableTemperateWorld;

    public static string BuildPlanetId(string starSystemId, PlanetType planetType) =>
        $"{starSystemId}{PlanetIdTypeMarker}{PlanetTypeCatalog.ToId(planetType)}";

    public static bool IsShowcaseSystem(SolarSystem.StarSystemRecord? system) =>
        system is not null
        && string.Equals(system.StarSystemType, ShowcaseSystemType, StringComparison.OrdinalIgnoreCase)
        && system.PlanetCount == PlanetCount;

    public static bool TryResolvePlanetType(string planetId, out PlanetType planetType)
    {
        planetType = default;
        if (string.IsNullOrWhiteSpace(planetId))
            return false;

        var markerIndex = planetId.LastIndexOf(PlanetIdTypeMarker, StringComparison.Ordinal);
        if (markerIndex < 0)
            return false;

        var slug = planetId[(markerIndex + PlanetIdTypeMarker.Length)..];
        try
        {
            planetType = PlanetTypeCatalog.FromId(slug);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
