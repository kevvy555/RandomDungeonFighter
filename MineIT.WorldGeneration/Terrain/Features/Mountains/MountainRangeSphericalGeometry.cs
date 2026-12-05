using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal static class MountainRangeSphericalGeometry
{
    private const int ArcDistanceSamples = 12;

    public static IReadOnlyList<Vector3D> BuildBoundaryConstrainedSpine(
        PlanetDefinition planet,
        IReadOnlyList<Vector3D> anchorDirections,
        int plateAId,
        int plateBId,
        double targetLengthMeters,
        double planetRadiusMeters,
        ArchetypeMountainParameters parameters)
    {
        if (anchorDirections.Count < 2)
            return Array.Empty<Vector3D>();

        var anchors = anchorDirections.Select(direction => direction.Normalize()).ToList();
        var rng = 0;
        return BuildBoundarySpine(
            anchors,
            targetLengthMeters,
            planetRadiusMeters,
            parameters,
            ref rng,
            applyCurvatureNoise: false);
    }

    public static IReadOnlyList<Vector3D> BuildBoundarySpine(
        IReadOnlyList<Vector3D> anchorDirections,
        double targetLengthMeters,
        double planetRadiusMeters,
        ArchetypeMountainParameters parameters,
        ref int rng) =>
        BuildBoundarySpine(
            anchorDirections,
            targetLengthMeters,
            planetRadiusMeters,
            parameters,
            ref rng,
            applyCurvatureNoise: false);

    public static IReadOnlyList<Vector3D> BuildBoundarySpine(
        IReadOnlyList<Vector3D> anchorDirections,
        double targetLengthMeters,
        double planetRadiusMeters,
        ArchetypeMountainParameters parameters,
        ref int rng,
        bool applyCurvatureNoise)
    {
        if (anchorDirections.Count == 0)
            return Array.Empty<Vector3D>();

        var anchors = anchorDirections.Select(direction => direction.Normalize()).ToList();
        if (anchors.Count < 2)
            return anchors;

        var legLengthsMeters = new double[anchors.Count - 1];
        var totalPathMeters = 0d;
        for (var index = 0; index < legLengthsMeters.Length; index++)
        {
            legLengthsMeters[index] = AngularDistanceRadians(anchors[index], anchors[index + 1]) * planetRadiusMeters;
            totalPathMeters += legLengthsMeters[index];
        }

        var effectiveLengthMeters = Math.Min(Math.Max(targetLengthMeters, 0d), totalPathMeters);
        var segmentCount = MountainRangeTierGeometry.ResolveSegmentCount(effectiveLengthMeters);
        var points = new List<Vector3D>(segmentCount + 1);
        for (var segment = 0; segment <= segmentCount; segment++)
        {
            var distanceAlongMeters = (segment / (double)segmentCount) * effectiveLengthMeters;
            points.Add(SampleAlongAnchors(anchors, legLengthsMeters, distanceAlongMeters));
        }

        if (applyCurvatureNoise)
            ApplyCurvatureNoise(points, parameters, ref rng);

        return points;
    }

    public static PolylineProximity DistanceToPolylineMeters(
        Vector3D pointDirection,
        IReadOnlyList<Vector3D> spineDirections,
        double planetRadiusMeters)
    {
        if (spineDirections.Count < 2)
            return new PolylineProximity(double.MaxValue, 0d);

        var point = pointDirection.Normalize();
        var bestDistance = double.MaxValue;
        var bestAxial = 0d;
        var totalLengthMeters = ComputeSpineLengthMeters(spineDirections, planetRadiusMeters);
        var traversedMeters = 0d;

        for (var index = 1; index < spineDirections.Count; index++)
        {
            var start = spineDirections[index - 1].Normalize();
            var end = spineDirections[index].Normalize();
            var segmentLengthMeters = AngularDistanceRadians(start, end) * planetRadiusMeters;
            var segmentProximity = DistanceToArcMeters(point, start, end, planetRadiusMeters);
            if (segmentProximity.DistanceMeters < bestDistance)
            {
                bestDistance = segmentProximity.DistanceMeters;
                var axialMeters = traversedMeters + (segmentProximity.AxialPosition01 * segmentLengthMeters);
                bestAxial = totalLengthMeters > 0d ? axialMeters / totalLengthMeters : 0d;
            }

            traversedMeters += segmentLengthMeters;
        }

        return new PolylineProximity(bestDistance, bestAxial);
    }

    public static double ComputeSpineLengthMeters(
        IReadOnlyList<Vector3D> spineDirections,
        double planetRadiusMeters)
    {
        if (spineDirections.Count < 2)
            return 0d;

        var lengthMeters = 0d;
        for (var index = 1; index < spineDirections.Count; index++)
        {
            lengthMeters += AngularDistanceRadians(
                spineDirections[index - 1].Normalize(),
                spineDirections[index].Normalize()) * planetRadiusMeters;
        }

        return lengthMeters;
    }

    public static SurfaceFeaturePoint ProjectDirectionToLocalPlane(
        Vector3D direction,
        SurfaceFeatureLocalCoordinates originLocal,
        double planetRadiusMeters)
    {
        var originAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(originLocal, planetRadiusMeters);
        var originDirection = CubeSphereProjection.ToUnitSphere(originAddress);
        var targetDirection = direction.Normalize();
        var dot = Math.Clamp(Vector3D.Dot(originDirection, targetDirection), -1d, 1d);
        var angleRadians = Math.Acos(dot);
        if (angleRadians <= 1e-12)
            return new SurfaceFeaturePoint(originLocal.LocalXMeters, originLocal.LocalZMeters);

        var tangential = targetDirection - (originDirection * dot);
        if (tangential.LengthSquared() <= 1e-18)
            return new SurfaceFeaturePoint(originLocal.LocalXMeters, originLocal.LocalZMeters);

        var tangentialDirection = tangential.Normalize();
        var (east, _, north) = SurfaceTangentBasis.Compute(originAddress);
        var offsetEastMeters = Vector3D.Dot(tangentialDirection, east) * angleRadians * planetRadiusMeters;
        var offsetNorthMeters = Vector3D.Dot(tangentialDirection, north) * angleRadians * planetRadiusMeters;
        return new SurfaceFeaturePoint(
            originLocal.LocalXMeters + offsetEastMeters,
            originLocal.LocalZMeters + offsetNorthMeters);
    }

    private static void ApplyCurvatureNoise(
        IList<Vector3D> points,
        ArchetypeMountainParameters parameters,
        ref int rng)
    {
        if (points.Count < 3)
            return;

        for (var index = 1; index < points.Count - 1; index++)
        {
            var previous = points[index - 1];
            var current = points[index];
            var next = points[index + 1];
            var tangent = (next - previous).Normalize();
            if (tangent.LengthSquared() <= 1e-18)
                continue;

            var radial = Vector3D.Cross(tangent, current).Normalize();
            if (radial.LengthSquared() <= 1e-18)
                continue;

            var curvature = MountainRangeFeatureFactory.Lerp(
                parameters.CurvatureAmplitudeMin,
                parameters.CurvatureAmplitudeMax,
                SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var noise = (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2d) - 1d;
            var rotationRadians = noise * curvature * 0.0015d;
            points[index] = RotateAroundAxis(current, radial, rotationRadians).Normalize();
        }
    }

    private static Vector3D RotateAroundAxis(Vector3D vector, Vector3D axis, double angleRadians)
    {
        var normalizedAxis = axis.Normalize();
        var cos = Math.Cos(angleRadians);
        var sin = Math.Sin(angleRadians);
        var dot = Vector3D.Dot(normalizedAxis, vector);
        var cross = Vector3D.Cross(normalizedAxis, vector);
        return (vector * cos) + (cross * sin) + (normalizedAxis * (dot * (1d - cos)));
    }

    private static Vector3D SampleAlongAnchors(
        IReadOnlyList<Vector3D> anchors,
        IReadOnlyList<double> legLengthsMeters,
        double distanceAlongMeters)
    {
        var remaining = Math.Max(distanceAlongMeters, 0d);
        for (var index = 0; index < legLengthsMeters.Count; index++)
        {
            var legLength = legLengthsMeters[index];
            if (remaining <= legLength || index == legLengthsMeters.Count - 1)
            {
                var t = legLength <= 1e-6d ? 0d : Math.Clamp(remaining / legLength, 0d, 1d);
                return Slerp(anchors[index], anchors[index + 1], t);
            }

            remaining -= legLength;
        }

        return anchors[^1];
    }

    private static ArcProximity DistanceToArcMeters(
        Vector3D point,
        Vector3D start,
        Vector3D end,
        double planetRadiusMeters)
    {
        var omega = AngularDistanceRadians(start, end);
        if (omega <= 1e-9)
        {
            return new ArcProximity(
                AngularDistanceRadians(point, start) * planetRadiusMeters,
                0d);
        }

        var bestDistance = double.MaxValue;
        var bestAxial = 0d;
        for (var sample = 0; sample <= ArcDistanceSamples; sample++)
        {
            var t = sample / (double)ArcDistanceSamples;
            var candidate = Slerp(start, end, t);
            var distanceMeters = AngularDistanceRadians(point, candidate) * planetRadiusMeters;
            if (distanceMeters < bestDistance)
            {
                bestDistance = distanceMeters;
                bestAxial = t;
            }
        }

        return new ArcProximity(bestDistance, bestAxial);
    }

    private static Vector3D Slerp(Vector3D from, Vector3D to, double t)
    {
        var clamped = Math.Clamp(t, 0d, 1d);
        var dot = Math.Clamp(Vector3D.Dot(from, to), -1d, 1d);
        var omega = Math.Acos(dot);
        if (omega <= 1e-9)
            return from;

        var sinOmega = Math.Sin(omega);
        var weightFrom = Math.Sin((1d - clamped) * omega) / sinOmega;
        var weightTo = Math.Sin(clamped * omega) / sinOmega;
        return ((from * weightFrom) + (to * weightTo)).Normalize();
    }

    private static double AngularDistanceRadians(Vector3D from, Vector3D to) =>
        Math.Acos(Math.Clamp(Vector3D.Dot(from.Normalize(), to.Normalize()), -1d, 1d));

    internal readonly record struct PolylineProximity(double DistanceMeters, double AxialPosition01);

    private readonly record struct ArcProximity(double DistanceMeters, double AxialPosition01);
}
