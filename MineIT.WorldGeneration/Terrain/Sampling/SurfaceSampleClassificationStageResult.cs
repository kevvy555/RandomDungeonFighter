
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Terrain.Sampling;

internal readonly record struct SurfaceSampleClassificationStageResult(
    double Slope,
    double NormalizedElevation,
    bool IsBasin,
    CoastalRealm CoastalRealm,
    CoastalBand CoastalBand,
    SurfaceLandform Landform,
    SurfaceLandformBlendWeights LandformBlendWeights,
    SurfaceBiome Biome,
    SurfaceClimateBiomeAffinities ClimateBiomeAffinities,
    SurfaceMaterial Material,
    SurfaceDebugValues DebugValues);
