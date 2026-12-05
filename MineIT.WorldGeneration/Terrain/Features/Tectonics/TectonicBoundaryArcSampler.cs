using MineIT.WorldGeneration.Terrain.Features.Mountains;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

internal static class TectonicBoundaryArcSampler
{
    public static double ComputeArcLengthMeters(
        IReadOnlyList<Vector3D> edgeDirections,
        double planetRadiusMeters)
    {
        if (edgeDirections.Count < 2)
            return 0d;

        var lengthMeters = 0d;
        for (var index = 1; index < edgeDirections.Count; index++)
        {
            lengthMeters += AngularDistanceRadians(edgeDirections[index - 1], edgeDirections[index])
                * planetRadiusMeters;
        }

        return lengthMeters;
    }

    public static IReadOnlyList<Vector3D> SliceArc(
        IReadOnlyList<Vector3D> edgeDirections,
        double startOffsetMeters,
        double lengthMeters,
        double planetRadiusMeters,
        ArchetypeMountainParameters parameters)
    {
        if (edgeDirections.Count < 2 || lengthMeters <= 0d)
            return Array.Empty<Vector3D>();

        var legLengthsMeters = BuildLegLengths(edgeDirections, planetRadiusMeters);
        var totalLengthMeters = legLengthsMeters.Sum();
        if (totalLengthMeters <= 0d)
            return Array.Empty<Vector3D>();

        var clampedStart = Math.Clamp(startOffsetMeters, 0d, Math.Max(totalLengthMeters - 1d, 0d));
        var clampedLength = Math.Min(Math.Max(lengthMeters, 0d), totalLengthMeters - clampedStart);
        if (clampedLength <= 0d)
            return Array.Empty<Vector3D>();

        var subPolyline = ExtractSubPolyline(
            edgeDirections,
            legLengthsMeters,
            clampedStart,
            clampedLength);
        if (subPolyline.Count < 2)
            return Array.Empty<Vector3D>();

        var segmentCount = MountainRangeTierGeometry.ResolveSegmentCount(
            Math.Min(clampedLength, ComputeArcLengthMeters(subPolyline, planetRadiusMeters)));
        var points = new List<Vector3D>(segmentCount + 1);
        var subLegLengths = BuildLegLengths(subPolyline, planetRadiusMeters);
        var subLengthMeters = subLegLengths.Sum();
        for (var segment = 0; segment <= segmentCount; segment++)
        {
            var distanceAlongMeters = (segment / (double)segmentCount) * subLengthMeters;
            points.Add(SampleAtDistance(subPolyline, subLegLengths, distanceAlongMeters));
        }

        return points;
    }

    public static Vector3D SampleAtAxialPosition(
        IReadOnlyList<Vector3D> edgeDirections,
        double axialPosition01,
        double planetRadiusMeters)
    {
        if (edgeDirections.Count == 0)
            return new Vector3D(0d, 1d, 0d);

        if (edgeDirections.Count == 1)
            return edgeDirections[0].Normalize();

        var legLengthsMeters = BuildLegLengths(edgeDirections, planetRadiusMeters);
        var totalLengthMeters = legLengthsMeters.Sum();
        return SampleAtDistance(edgeDirections, legLengthsMeters, totalLengthMeters * Math.Clamp(axialPosition01, 0d, 1d));
    }

    private static List<Vector3D> ExtractSubPolyline(
        IReadOnlyList<Vector3D> edgeDirections,
        IReadOnlyList<double> legLengthsMeters,
        double startOffsetMeters,
        double lengthMeters)
    {
        var endOffsetMeters = startOffsetMeters + lengthMeters;
        var points = new List<Vector3D>
        {
            SampleAtDistance(edgeDirections, legLengthsMeters, startOffsetMeters),
        };

        var traversedMeters = 0d;
        for (var index = 0; index < legLengthsMeters.Count; index++)
        {
            var legStartMeters = traversedMeters;
            var legEndMeters = traversedMeters + legLengthsMeters[index];
            if (legEndMeters > startOffsetMeters && legStartMeters < endOffsetMeters)
            {
                var vertexDistance = legEndMeters;
                if (vertexDistance > startOffsetMeters && vertexDistance < endOffsetMeters)
                    points.Add(edgeDirections[index + 1]);
            }

            traversedMeters = legEndMeters;
        }

        var endPoint = SampleAtDistance(edgeDirections, legLengthsMeters, endOffsetMeters);
        if (AngularDistanceRadians(points[^1], endPoint) > 1e-9)
            points.Add(endPoint);

        return points;
    }

    private static double AngularDistanceRadians(Vector3D from, Vector3D to) =>
        Math.Acos(Math.Clamp(Vector3D.Dot(from.Normalize(), to.Normalize()), -1d, 1d));

    private static double[] BuildLegLengths(IReadOnlyList<Vector3D> edgeDirections, double planetRadiusMeters)
    {
        var legLengthsMeters = new double[edgeDirections.Count - 1];
        for (var index = 0; index < legLengthsMeters.Length; index++)
        {
            legLengthsMeters[index] = AngularDistanceRadians(edgeDirections[index], edgeDirections[index + 1])
                * planetRadiusMeters;
        }

        return legLengthsMeters;
    }

    private static Vector3D SampleAtDistance(
        IReadOnlyList<Vector3D> edgeDirections,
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
                return Slerp(edgeDirections[index], edgeDirections[index + 1], t);
            }

            remaining -= legLength;
        }

        return edgeDirections[^1];
    }

    private static Vector3D Slerp(Vector3D from, Vector3D to, double t)
    {
        var clamped = Math.Clamp(t, 0d, 1d);
        var dot = Math.Clamp(Vector3D.Dot(from.Normalize(), to.Normalize()), -1d, 1d);
        var omega = Math.Acos(dot);
        if (omega <= 1e-9)
            return from.Normalize();

        var sinOmega = Math.Sin(omega);
        var weightFrom = Math.Sin((1d - clamped) * omega) / sinOmega;
        var weightTo = Math.Sin(clamped * omega) / sinOmega;
        return ((from * weightFrom) + (to * weightTo)).Normalize();
    }
}
