namespace MineIT.WorldGeneration.Maps.Moisture;

public readonly record struct MoistureZoneEvaluation(
    double MacroMoisture01,
    double ShoreDistanceKilometers,
    double Rainfall01 = 0d,
    double Evaporation01 = 0d);
