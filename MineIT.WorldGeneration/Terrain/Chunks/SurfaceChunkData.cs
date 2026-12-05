
namespace MineIT.WorldGeneration.Terrain.Chunks;

public sealed record SurfaceChunkData(
    string PlanetId,
    CubeSphereChunkCoordinate Coordinate,
    int Resolution,
    double ChunkSizeMeters,
    CubeSphereSurfaceAddress OriginAddress,
    IReadOnlyList<SurfaceVertexSample> Samples,
    IReadOnlyList<SurfaceVertexSample> BorderSamples,
    IReadOnlyList<ForestTreeInstance> ForestTrees);
