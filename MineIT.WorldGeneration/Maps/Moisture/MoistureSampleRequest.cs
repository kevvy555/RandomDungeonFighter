using MineIT.WorldGeneration.Maps.Temperature;

namespace MineIT.WorldGeneration.Maps.Moisture;

public readonly record struct MoistureSampleRequest(
    Vector3D Direction,
    double ClimateElevationMeters,
    double WaterLevelMeters,
    double WaterDepthMeters,
    double DominantBasinStrength,
    double BasinMask,
    SurfaceWaterBodyKind WaterBodyKind,
    SurfaceLiquidKind LiquidKind,
    double TemperatureC,
    TemperatureBand TemperatureBand,
    double PlanetRadiusMeters,
    PlanetGenerationProfile Profile,
    int Seed,
    double MacroMoisture01,
    double Rainfall01 = 0d,
    double Evaporation01 = 0d);
