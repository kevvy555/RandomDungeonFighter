using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Sampling;

internal readonly record struct SurfaceSampleHydrologyClimateStageResult(
    SurfaceWaterClassification Water,
    double ClimateElevationMeters,
    TemperatureEvaluation Temperature,
    double RegionalTemperatureC,
    TemperatureBand RegionalTemperatureBand,
    SurfaceLiquidState Liquid,
    MoistureEvaluation Moisture,
    double HydroEquivalentMajorRadiusMeters = 0d);
