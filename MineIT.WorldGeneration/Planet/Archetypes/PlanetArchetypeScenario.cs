using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public sealed record PlanetArchetypeScenario(
    PlanetHeaderRecord Header,
    StarSystemRecord System,
    int PlanetSeed,
    ArchetypePreDerivedOverrides? DefaultOverrides = null);
