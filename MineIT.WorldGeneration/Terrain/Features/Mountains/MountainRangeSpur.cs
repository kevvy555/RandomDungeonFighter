namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public sealed record MountainRangeSpur(
    IReadOnlyList<SurfaceFeaturePoint> Points,
    double WidthScale,
    double HeightScale);
