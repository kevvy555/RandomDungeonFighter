using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Create;

public static class PlanetTypeShowcaseWorldFactory
{
    public static ProceduralWorldCreateResult Create(
        int universeSeed,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        double? landingRadiusMetersOverride = null,
        string? landingDisplayNameOverride = null,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        ArgumentNullException.ThrowIfNull(generation);
        ArgumentNullException.ThrowIfNull(tuning);

        var universe = UniverseGenerator.Create(universeSeed, generation, tuning: tuning.Universe);
        var home = PlayerHomeSystemSelector.Select(universe, generation, tuning.Galaxy);
        var showcaseSystem = PlanetTypeShowcaseSystemBuilder.Build(home.StarSystem, generation);
        var landingType = PlanetTypeShowcaseIds.LandingPlanetType;
        var landingHeader = PlanetTypeShowcaseSystemBuilder.FindPlanet(showcaseSystem, landingType)
            ?? throw new InvalidOperationException(
                $"Showcase system is missing landing planet type '{landingType}'.");

        var radiusMeters = landingRadiusMetersOverride
            ?? PlanetTypeShowcasePresets.ResolveRadiusMeters(landingType, generation);
        var displayName = !string.IsNullOrWhiteSpace(landingDisplayNameOverride)
            ? landingDisplayNameOverride
            : PlanetTypeCatalog.GetDisplayName(landingType);

        var resolvedHeader = landingHeader with { RadiusKm = radiusMeters / 1000d };
        var context = PlanetTypeShowcasePresets.BuildCreateContext(
            resolvedHeader,
            showcaseSystem,
            home.Home.Galaxy,
            universe,
            generation,
            tuning,
            landingType,
            radiusMeters,
            displayName,
            terrainProfileOverride);
        var planet = PlanetCreatePipeline.Create(context);

        return new ProceduralWorldCreateResult(
            universe,
            home.Home.Galaxy,
            showcaseSystem,
            resolvedHeader,
            planet);
    }
}
