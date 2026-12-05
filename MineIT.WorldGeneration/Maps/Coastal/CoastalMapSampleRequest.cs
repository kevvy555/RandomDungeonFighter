using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Maps.Coastal;

public readonly record struct CoastalMapSampleRequest(
    double HeightMeters,
    double SeaLevelMeters,
    double MacroShelfHeightMeters,
    double WaterDepthMeters,
    SurfaceWaterBodyKind WaterBodyKind,
    bool EnableOceanOpenWater,
    bool InBasinDepression,
    bool OnBasinRim);
