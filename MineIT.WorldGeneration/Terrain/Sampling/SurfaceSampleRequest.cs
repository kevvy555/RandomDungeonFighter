namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct SurfaceSampleRequest(
    string PlanetId,
    CubeSphereSurfaceAddress Address,
    bool IncludeSlope = true,
    bool IncludeInlandHydrology = true);
