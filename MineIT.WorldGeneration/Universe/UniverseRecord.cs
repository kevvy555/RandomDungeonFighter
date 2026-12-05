namespace MineIT.WorldGeneration.Universe;

public sealed record UniverseRecord(
    string UniverseId,
    int Seed,
    int GenerationVersion,
    string Name,
    string AgeRange,
    double UniverseAgeGa,
    string SizeClass,
    int GalaxyGroupCount,
    double GalaxyCountBias,
    double Volatility,
    double CosmicVolatileSeed,
    double CosmicChemistryBaseline,
    Generation.DiscoveryState DiscoveryState = Generation.DiscoveryState.Explored);
