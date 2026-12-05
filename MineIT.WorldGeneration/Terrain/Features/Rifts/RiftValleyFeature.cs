using MineIT.WorldGeneration.Terrain.Features.Mountains;

namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

public sealed record RiftValleyFeature(
    long FeatureId,
    CubeSphereFaceId Face,
    IReadOnlyList<Vector3D> SpineUnitDirections,
    double TroughWidthMeters,
    double MaxDepthMeters,
    MountainRangeTier Tier,
    RiftValleyKind Kind,
    int Seed);
