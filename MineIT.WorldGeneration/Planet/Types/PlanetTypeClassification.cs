namespace MineIT.WorldGeneration.Planet.Types;

public sealed record PlanetTypeClassification(
    PlanetType PrimaryType,
    IReadOnlyDictionary<PlanetType, double> WeightedDistances);
