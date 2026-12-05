using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Terrain.Debug;

/// <summary>Immutable diagnostic values populated by the existing terrain and climate sampling pipeline.</summary>
public readonly record struct SurfaceDebugValues(
    double ContinentalMask,
    double MountainMask,
    double MountainRidge,
    double BasinMask,
    double RollingHillNoise,
    double LocalHillNoise,
    double RoughnessNoise,
    double TemperatureC,
    TemperatureBand TemperatureBand,
    double LatitudeTemperatureModifier,
    double ElevationTemperatureModifier,
    double RegionalTemperatureModifier,
    double VolcanicTemperatureModifier,
    double Moisture,
    double WaterPresence,
    MoistureBand MoistureBand,
    double BasinMoistureContribution,
    double RainfallMoistureContribution,
    double EvaporationMoisturePenalty,
    double TemperatureMoisturePenalty,
    double IceCoverage);
