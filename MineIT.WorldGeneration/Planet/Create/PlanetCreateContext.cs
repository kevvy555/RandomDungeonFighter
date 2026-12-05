using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Galaxy;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Universe;

namespace MineIT.WorldGeneration.Planet.Create;

public sealed record PlanetCreateContext(
    PlanetHeaderRecord Header,
    StarSystemRecord System,
    GalaxyRecord Galaxy,
    UniverseRecord Universe,
    GenerationContentCatalog Generation,
    PlanetCreateTuning Tuning,
    string DisplayName,
    double RadiusMeters,
    PlanetTerrainProfile? TerrainProfileOverride = null,
    PlanetArchetypeAttributes? ArchetypeAttributesOverride = null,
    PlanetArchetypeScenario? ArchetypeScenario = null,
    ArchetypePreDerivedOverrides? ArchetypePreDerivedOverrides = null,
    ArchetypePostDerivedOverrides? ArchetypePostDerivedOverrides = null,
    PlanetType? PrimaryTypeOverride = null);
