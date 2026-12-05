namespace MineIT.WorldGeneration.Maps.Coastal;

public readonly record struct DistanceMapEvaluation(
    CoastalMapEvaluation Evaluation,
    double ShoreDistanceKilometers);
