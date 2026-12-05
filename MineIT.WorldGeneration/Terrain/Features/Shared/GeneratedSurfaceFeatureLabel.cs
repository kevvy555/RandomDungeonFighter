
namespace MineIT.WorldGeneration.Terrain.Features.Shared;

public sealed record GeneratedSurfaceFeatureLabel(
    long FeatureId,
    string KindLabel,
    CubeSphereSurfaceAddress AnchorAddress);
