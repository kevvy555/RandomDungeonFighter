using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

public readonly record struct MountainDebugOverlaySample(
    bool HasMountain,
    MountainRangeFeature? MountainFeature,
    double MountainDistanceMeters,
    bool HasBoundary,
    TectonicPlateBoundarySegment? BoundarySegment,
    double BoundaryDistanceMeters);

public static class MountainDebugOverlaySampler
{
    public static MountainDebugOverlaySample Sample(
        PlanetDefinition planet,
        Vector3D unitDirection,
        IReadOnlyList<MountainRangeFeature> mountainRanges)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(mountainRanges);

        var normalized = unitDirection.Normalize();
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(
            CubeSphereProjection.FromUnitSphere(normalized, planet.RadiusMeters),
            planet.RadiusMeters);

        MountainRangeFeature? nearestMountain = null;
        var nearestMountainDistance = double.MaxValue;
        foreach (var feature in mountainRanges)
        {
            if (feature.SpineUnitDirections.Count < 2 && feature.Face != local.Face)
                continue;

            var distance = ComputeDistanceToFeature(normalized, local.LocalXMeters, local.LocalZMeters, feature, planet.RadiusMeters);
            if (distance >= nearestMountainDistance)
                continue;

            nearestMountainDistance = distance;
            nearestMountain = feature;
        }

        var edge = TectonicPlateBoundaryEdgeSampler.Sample(planet, normalized);

        var hasMountain = nearestMountain is not null
            && nearestMountainDistance <= nearestMountain.FoothillWidthMeters;

        return new MountainDebugOverlaySample(
            hasMountain,
            hasMountain ? nearestMountain : null,
            nearestMountainDistance,
            edge.IsOnBoundary,
            edge.IsOnBoundary ? edge.Segment : null,
            edge.IsOnBoundary ? 0d : double.MaxValue);
    }

    private static double ComputeDistanceToFeature(
        Vector3D unitDirection,
        double pointX,
        double pointZ,
        MountainRangeFeature feature,
        double planetRadiusMeters)
    {
        var best = double.MaxValue;
        if (feature.SpineUnitDirections.Count >= 2)
        {
            best = Math.Min(
                best,
                MountainRangeSphericalGeometry.DistanceToPolylineMeters(
                    unitDirection,
                    feature.SpineUnitDirections,
                    planetRadiusMeters).DistanceMeters);
        }
        else if (feature.SpinePoints.Count >= 2)
        {
            best = Math.Min(best, DistanceToPolyline(pointX, pointZ, feature.SpinePoints));
        }

        foreach (var spur in feature.Spurs)
        {
            if (spur.Points.Count >= 2)
                best = Math.Min(best, DistanceToPolyline(pointX, pointZ, spur.Points));
        }

        return best;
    }

    private static double DistanceToPolyline(
        double pointX,
        double pointZ,
        IReadOnlyList<SurfaceFeaturePoint> points)
    {
        var best = double.MaxValue;
        for (var index = 1; index < points.Count; index++)
        {
            var start = points[index - 1];
            var end = points[index];
            var dx = end.XMeters - start.XMeters;
            var dz = end.ZMeters - start.ZMeters;
            var lengthSquared = (dx * dx) + (dz * dz);
            if (lengthSquared <= 1e-6d)
                continue;

            var t = Math.Clamp(
                (((pointX - start.XMeters) * dx) + ((pointZ - start.ZMeters) * dz)) / lengthSquared,
                0d,
                1d);
            var closestX = start.XMeters + (dx * t);
            var closestZ = start.ZMeters + (dz * t);
            var deltaX = pointX - closestX;
            var deltaZ = pointZ - closestZ;
            best = Math.Min(best, Math.Sqrt((deltaX * deltaX) + (deltaZ * deltaZ)));
        }

        return best;
    }
}
