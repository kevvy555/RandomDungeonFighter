using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class PlanetArchetypePresetComposer
{
    public static ArchetypePreDerivedOverrides MergeScenarioOverrides(
        PlanetArchetypeScenario scenario,
        ArchetypePreDerivedOverrides? additionalOverrides) =>
        scenario.DefaultOverrides?.Merge(additionalOverrides) ?? additionalOverrides ?? new ArchetypePreDerivedOverrides();

    public static PlanetCreateContext BuildCreateContext(
        PlanetArchetypeScenario scenario,
        GalaxyRecord galaxy,
        UniverseRecord universe,
        GenerationContentCatalog generation,
        PlanetCreateTuning tuning,
        string displayName,
        double radiusMeters,
        ArchetypePreDerivedOverrides? additionalOverrides = null,
        PlanetTerrainProfile? terrainProfileOverride = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(galaxy);
        ArgumentNullException.ThrowIfNull(universe);
        ArgumentNullException.ThrowIfNull(generation);
        ArgumentNullException.ThrowIfNull(tuning);

        var overrides = MergeScenarioOverrides(scenario, additionalOverrides);
        return new PlanetCreateContext(
            scenario.Header,
            scenario.System,
            galaxy,
            universe,
            generation,
            tuning,
            displayName,
            radiusMeters,
            terrainProfileOverride,
            ArchetypeAttributesOverride: null,
            ArchetypeScenario: scenario,
            ArchetypePreDerivedOverrides: overrides);
    }
}
