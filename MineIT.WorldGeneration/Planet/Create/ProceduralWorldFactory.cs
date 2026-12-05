using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Create;

public sealed record ProceduralWorldCreateResult(
    UniverseRecord Universe,
    GalaxyRecord HomeGalaxy,
    StarSystemRecord HomeSystem,
    PlanetHeaderRecord ActivePlanetHeader,
    PlanetDefinition Planet);

public static class ProceduralWorldFactory
{
    public static ProceduralWorldCreateResult Create(
        int universeSeed,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        string planetId,
        string displayName,
        double radiusMeters,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        ArgumentNullException.ThrowIfNull(generation);
        ArgumentNullException.ThrowIfNull(tuning);

        var universe = UniverseGenerator.Create(universeSeed, generation, tuning: tuning.Universe);
        var home = PlayerHomeSystemSelector.Select(universe, generation, tuning.Galaxy);
        var header = PlanetCreateContextBuilder.SelectHomePlanetHeader(
            home.StarSystem,
            planetId,
            radiusMeters);
        var resolvedDisplayName = !string.IsNullOrWhiteSpace(header.DisplayName)
            ? header.DisplayName
            : displayName;

        var context = new PlanetCreateContext(
            header,
            home.StarSystem,
            home.Home.Galaxy,
            universe,
            generation,
            tuning,
            resolvedDisplayName,
            radiusMeters,
            terrainProfileOverride);
        var planet = PlanetCreatePipeline.Create(context);

        return new ProceduralWorldCreateResult(
            universe,
            home.Home.Galaxy,
            home.StarSystem,
            header,
            planet);
    }
}
