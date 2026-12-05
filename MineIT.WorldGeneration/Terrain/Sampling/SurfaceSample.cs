using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Geology;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct SurfaceSample(
    double HeightMeters,
    double WaterLevelMeters,
    double WaterDepthMeters,
    double Slope,
    SurfaceLandform Landform,
    SurfaceBiome Biome,
    SurfaceMaterial Material,
    SurfaceDebugValues DebugValues,
    SurfaceLandformBlendWeights LandformBlendWeights,
    double NormalizedElevation,
    double BasinStrength,
    bool IsBelowSeaLevel,
    bool IsBasin,
    CoastalRealm CoastalRealm,
    CoastalBand CoastalBand,
    SurfaceWaterBodyKind WaterBodyKind,
    SurfaceWaterbodyType WaterbodyType,
    SurfaceLiquidKind LiquidKind,
    SurfaceLiquidPhase LiquidPhase,
    double TemperatureC,
    TemperatureBand TemperatureBand,
    double RegionalTemperatureC,
    TemperatureBand RegionalTemperatureBand,
    double Moisture,
    double WaterPresence,
    MoistureBand MoistureBand,
    SurfaceClimateBiomeAffinities ClimateBiomeAffinities,
    SurfaceClimateBiomeBlendWeights ClimateBiomeBlendWeights,
    bool IsBeachCandidate = false,
    SurfaceHydrosphere Hydrosphere = SurfaceHydrosphere.None,
    GeologyProvince GeologyProvince = GeologyProvince.None,
    SurfaceCoverProfile SurfaceCoverProfile = default,
    SurfaceWaterBodyId WaterBodyId = default)
{
    public static SurfaceCoverProfile EmptyCoverProfile => SurfaceCoverProfile.Empty;
}
