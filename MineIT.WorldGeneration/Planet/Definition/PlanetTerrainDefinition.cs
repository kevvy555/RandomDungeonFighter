namespace MineIT.WorldGeneration.Planet.Definition;

public sealed record PlanetTerrainDefinition(
    int Seed,
    int GeneratorVersion,
    PlanetTerrainProfile Profile);
