
namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct SurfaceVertexSample(
    int GridX,
    int GridZ,
    CubeSphereSurfaceAddress SurfaceAddress,
    SurfaceSample SurfaceSample);
