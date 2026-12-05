using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public static class MountainRangeOverviewReliefSampler
{
    public static double SampleContributionMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        MountainRangeFeature range)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(range);

        if (range.MaxHeightMeters <= 0d)
            return 0d;

        if (range.SpineUnitDirections.Count >= 2)
        {
            return MountainRangeEvaluator.EvaluateRange(planet, unitDirection, range, 0d, 0d).Meters;
        }

        var address = CubeSphereProjection.FromUnitSphere(unitDirection, planet.RadiusMeters);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);
        return MountainRangeEvaluator.EvaluateRange(
            planet,
            unitDirection,
            range,
            local.LocalXMeters,
            local.LocalZMeters).Meters;
    }

    public static double NormalizeContribution01(double contributionMeters, MountainRangeFeature range)
    {
        ArgumentNullException.ThrowIfNull(range);

        if (range.MaxHeightMeters <= 0d)
            return 0d;

        return Math.Clamp(contributionMeters / range.MaxHeightMeters, 0d, 1d);
    }
}
