namespace MineIT.WorldGeneration.Terrain.Height;

internal readonly record struct TerrainNoiseLayerEvaluation(
    double HeightMeters,
    SurfaceDebugValues DebugValues,
    double MountainMask,
    double BasinMask,
    double HillMask,
    double HillRegionGain,
    double NoiseMountainMeters,
    double BroadHillMeters,
    double RollingHillMeters,
    double LocalHillMeters,
    double HillCountryBumpMeters,
    double HillCountryMicroMeters,
    double BasinMeters);
