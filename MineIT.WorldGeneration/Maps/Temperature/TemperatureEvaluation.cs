namespace MineIT.WorldGeneration.Maps.Temperature;

public readonly record struct TemperatureEvaluation(
    double TemperatureC,
    double LatitudeModifier,
    double ElevationModifier,
    double RegionalNoiseModifier,
    double VolcanicModifier,
    TemperatureBand Band);
