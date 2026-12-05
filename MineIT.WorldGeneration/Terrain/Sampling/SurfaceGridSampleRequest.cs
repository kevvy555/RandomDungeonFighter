namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct SurfaceGridSampleRequest(
    string PlanetId,
    CubeSphereFaceId FaceId,
    double OriginU,
    double OriginV,
    double StepU,
    double StepV,
    int Width,
    int Height,
    bool IncludeSlope = false,
    bool IncludeInlandHydrology = true);
