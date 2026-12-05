namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct SurfaceGridSampleOptions(
    int MaxParallelism = 0,
    CancellationToken CancellationToken = default,
    bool SkipFeatureRegionWarm = false,
    bool BakeSlope = true,
    double SpacingMeters = 0d);
