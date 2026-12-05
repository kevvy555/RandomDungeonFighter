
namespace MineIT.WorldGeneration.Terrain.Sampling;

internal readonly record struct SurfaceSampleCoordinates(
    SurfaceSampleRequest SampleRequest,
    Vector3D UnitDirection,
    SurfaceFeatureLocalCoordinates Local);
