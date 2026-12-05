
namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public sealed record MountainRangeFeature(
    long FeatureId,
    CubeSphereFaceId Face,
    IReadOnlyList<SurfaceFeaturePoint> SpinePoints,
    IReadOnlyList<Vector3D> SpineUnitDirections,
    IReadOnlyList<MountainRangeSpur> Spurs,
    IReadOnlyList<MountainRangePass> Passes,
    double CoreWidthMeters,
    double FoothillWidthMeters,
    double MaxHeightMeters,
    MountainRangeTier Tier,
    double FalloffPower,
    double RidgeSharpness,
    double PeakDensity,
    int Seed,
    MountainRangeSourceKind SourceKind = MountainRangeSourceKind.Boundary)
{
    public static SurfaceFeaturePoint GetSpineMidpoint(MountainRangeFeature range)
    {
        if (range.SpinePoints.Count == 0)
            return new SurfaceFeaturePoint(0d, 0d);

        var midIndex = range.SpinePoints.Count / 2;
        return range.SpinePoints[midIndex];
    }
}
