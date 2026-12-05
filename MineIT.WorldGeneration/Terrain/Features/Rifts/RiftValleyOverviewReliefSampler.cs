using MineIT.WorldGeneration.Coordinates.Geometry;

namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

/// <summary>
/// Overview-relief helper for rift valleys (divergent valleys and transform cracks),
/// mirroring <c>MountainRangeOverviewReliefSampler</c> but for carved depth so the
/// planet overview can shade depth variation along a trough.
/// </summary>
public static class RiftValleyOverviewReliefSampler
{
    public static double SampleContributionMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        RiftValleyFeature feature)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(feature);

        if (feature.MaxDepthMeters <= 0d)
            return 0d;

        return RiftValleyEvaluator.Evaluate(planet, unitDirection, feature).DepressionMeters;
    }

    public static double NormalizeContribution01(double contributionMeters, RiftValleyFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        if (feature.MaxDepthMeters <= 0d)
            return 0d;

        return Math.Clamp(contributionMeters / feature.MaxDepthMeters, 0d, 1d);
    }
}
