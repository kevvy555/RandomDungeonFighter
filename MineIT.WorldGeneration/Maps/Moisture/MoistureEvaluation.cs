namespace MineIT.WorldGeneration.Maps.Moisture;

public readonly record struct MoistureEvaluation(
    double Moisture,
    double WaterPresence,
    MoistureBand Band,
    double BaseMoisture,
    double WaterBodyContribution,
    double BasinContribution,
    double RainfallContribution,
    double EvaporationPenalty,
    double TemperaturePenalty,
    double IceCoverage);
