namespace MineIT.WorldGeneration.Terrain.Features.Shared;

internal readonly record struct PolylineDistanceResult(
    double DistanceMeters,
    double AxialPosition01,
    double SegmentIndex);

internal static class TerrainShapeMath
{
    public static double Clamp01(double value) => Math.Clamp(value, 0d, 1d);

    public static double SmoothBand(double distance01, double inner, double outer)
    {
        if (distance01 <= inner)
            return 0d;

        if (distance01 >= outer)
            return 0d;

        var t = (distance01 - inner) / Math.Max(outer - inner, 1e-9);
        return t * t * (3d - (2d * t));
    }

    public static double DistanceToSegmentMeters(
        double pointX,
        double pointZ,
        double startX,
        double startZ,
        double endX,
        double endZ)
    {
        var dx = endX - startX;
        var dz = endZ - startZ;
        var lengthSquared = (dx * dx) + (dz * dz);
        if (lengthSquared <= 1e-9)
            return Math.Sqrt(((pointX - startX) * (pointX - startX)) + ((pointZ - startZ) * (pointZ - startZ)));

        var t = Clamp01((((pointX - startX) * dx) + ((pointZ - startZ) * dz)) / lengthSquared);
        var closestX = startX + (t * dx);
        var closestZ = startZ + (t * dz);
        var offsetX = pointX - closestX;
        var offsetZ = pointZ - closestZ;
        return Math.Sqrt((offsetX * offsetX) + (offsetZ * offsetZ));
    }

    public static PolylineDistanceResult DistanceToPolylineMeters(
        double pointX,
        double pointZ,
        IReadOnlyList<SurfaceFeaturePoint> points)
    {
        if (points.Count == 0)
            return new PolylineDistanceResult(double.PositiveInfinity, 0d, 0d);

        if (points.Count == 1)
        {
            var dx = pointX - points[0].XMeters;
            var dz = pointZ - points[0].ZMeters;
            return new PolylineDistanceResult(Math.Sqrt((dx * dx) + (dz * dz)), 0d, 0d);
        }

        var segmentLengths = new double[points.Count - 1];
        var totalLength = 0d;
        for (var i = 0; i < points.Count - 1; i++)
        {
            var dx = points[i + 1].XMeters - points[i].XMeters;
            var dz = points[i + 1].ZMeters - points[i].ZMeters;
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            segmentLengths[i] = length;
            totalLength += length;
        }

        var bestDistance = double.PositiveInfinity;
        var bestAxial = 0d;
        var bestSegment = 0d;
        var traversed = 0d;

        for (var i = 0; i < points.Count - 1; i++)
        {
            var start = points[i];
            var end = points[i + 1];
            var dx = end.XMeters - start.XMeters;
            var dz = end.ZMeters - start.ZMeters;
            var lengthSquared = (dx * dx) + (dz * dz);
            double segmentT;
            double closestX;
            double closestZ;

            if (lengthSquared <= 1e-9)
            {
                segmentT = 0d;
                closestX = start.XMeters;
                closestZ = start.ZMeters;
            }
            else
            {
                segmentT = Clamp01((((pointX - start.XMeters) * dx) + ((pointZ - start.ZMeters) * dz)) / lengthSquared);
                closestX = start.XMeters + (segmentT * dx);
                closestZ = start.ZMeters + (segmentT * dz);
            }

            var offsetX = pointX - closestX;
            var offsetZ = pointZ - closestZ;
            var distance = Math.Sqrt((offsetX * offsetX) + (offsetZ * offsetZ));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                var alongSegment = segmentLengths[i] * segmentT;
                bestAxial = totalLength <= 1e-9 ? 0d : Clamp01((traversed + alongSegment) / totalLength);
                bestSegment = i + segmentT;
            }

            traversed += segmentLengths[i];
        }

        return new PolylineDistanceResult(bestDistance, bestAxial, bestSegment);
    }
}
