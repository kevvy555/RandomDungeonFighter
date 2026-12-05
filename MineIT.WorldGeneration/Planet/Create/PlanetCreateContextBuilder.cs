using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Create;

public static class PlanetCreateContextBuilder
{
    public static PlanetCreateContext BuildFromUniverseSeed(
        int universeSeed,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        string planetId,
        string displayName,
        double radiusMeters,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        var universe = UniverseGenerator.Create(universeSeed, generation, tuning: tuning.Universe);
        var home = PlayerHomeSystemSelector.Select(universe, generation, tuning.Galaxy);
        var header = SelectHomePlanetHeader(home.StarSystem, planetId, radiusMeters);

        return new PlanetCreateContext(
            header,
            home.StarSystem,
            home.Home.Galaxy,
            universe,
            generation,
            tuning,
            displayName,
            radiusMeters,
            terrainProfileOverride);
    }

    public static PlanetCreateContext BuildFromExistingWorld(
        PlanetHeaderRecord header,
        StarSystemRecord system,
        GalaxyRecord galaxy,
        UniverseRecord universe,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        double radiusMeters,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(galaxy);
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(generation);
        ArgumentNullException.ThrowIfNull(tuning);

        var displayName = !string.IsNullOrWhiteSpace(header.DisplayName)
            ? header.DisplayName
            : header.PlanetId;

        return new PlanetCreateContext(
            header,
            system,
            galaxy,
            universe,
            generation,
            tuning,
            displayName,
            radiusMeters,
            terrainProfileOverride);
    }

    public static PlanetHeaderRecord SelectHomePlanetHeader(
        StarSystemRecord system,
        string planetId,
        double radiusMeters)
    {
        var rockyPlanets = system.Planets
            .Where(planet => string.Equals(planet.BodyKind, "RockyPlanet", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var selected = rockyPlanets.FirstOrDefault(planet =>
                string.Equals(planet.OrbitZone, "Habitable", StringComparison.OrdinalIgnoreCase))
            ?? rockyPlanets.FirstOrDefault()
            ?? system.Planets[0];

        return selected with
        {
            PlanetId = planetId,
            RadiusKm = radiusMeters / 1000d,
        };
    }
}
