namespace MineIT.WorldGeneration.Coordinates.CubeSphere;

public readonly record struct CubeSphereChunkCoordinate(
    CubeSphereFaceId FaceId,
    int LodLevel,
    long X,
    long Y);
