using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Types;

public static class PlanetTypeShowcasePresets
{
    public static PlanetArchetypeScenario BuildScenario(
        PlanetType planetType,
        PlanetHeaderRecord header,
        StarSystemRecord system,
        GenerationContentCatalog generation)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(generation);

        var overrides = PlanetTypeShowcaseCentroidOverridesBuilder.Build(planetType, generation);
        return new PlanetArchetypeScenario(
            header,
            system,
            header.PlanetSeed,
            overrides);
    }

    public static ArchetypePreDerivedOverrides BuildOverrides(
        PlanetType planetType,
        GenerationContentCatalog generation) =>
        PlanetTypeShowcaseCentroidOverridesBuilder.Build(planetType, generation);

    public static PlanetCreateContext BuildCreateContext(
        PlanetHeaderRecord header,
        StarSystemRecord system,
        GalaxyRecord galaxy,
        UniverseRecord universe,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        PlanetType planetType,
        double radiusMeters,
        string? displayNameOverride = null,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        var scenario = BuildScenario(planetType, header, system, generation);
        var displayName = !string.IsNullOrWhiteSpace(displayNameOverride)
            ? displayNameOverride
            : PlanetTypeCatalog.GetDisplayName(planetType);

        return PlanetArchetypePresetComposer.BuildCreateContext(
            scenario,
            galaxy,
            universe,
            generation,
            tuning,
            displayName,
            radiusMeters,
            terrainProfileOverride: terrainProfileOverride) with
        {
            PrimaryTypeOverride = planetType,
            ArchetypePostDerivedOverrides = PlanetTypeShowcaseCentroidOverridesBuilder.BuildPostDerivedOverrides(
                planetType,
                generation),
        };
    }

    public static double ResolveRadiusMeters(PlanetType planetType, GenerationContentCatalog generation) =>
        PlanetTypeShowcaseCentroidOverridesBuilder.ResolveRadiusKm(planetType, generation) * 1000d;
}
