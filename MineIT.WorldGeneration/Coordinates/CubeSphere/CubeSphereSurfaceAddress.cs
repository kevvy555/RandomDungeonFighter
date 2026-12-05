namespace MineIT.WorldGeneration.Coordinates.CubeSphere;

public readonly record struct CubeSphereSurfaceAddress(
    CubeSphereFaceId FaceId,
    double U,
    double V,
    double ElevationMeters);
