using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal static class ShorelineDistanceTransformBuilder
{
    private const double UnreachableDistanceKilometers = double.PositiveInfinity;

    public static DistanceBandGrid Build(
        PlanetDefinition planet,
        int cellsPerEdge,
        double faceUvExtent)
    {
        var fields = BuildDistanceFields(planet, cellsPerEdge, faceUvExtent);
        var mask = fields.Mask;
        var totalCells = mask.IsOcean.Length;
        var evaluations = new DistanceMapEvaluation[totalCells];
        for (var index = 0; index < totalCells; index++)
        {
            var distanceKm = mask.IsOcean[index]
                ? fields.OceanDistanceKilometers[index]
                : fields.LandDistanceKilometers[index];
            if (double.IsPositiveInfinity(distanceKm))
                distanceKm = 0d;

            var evaluation = CoastalBandDistanceClassifier.Classify(
                mask.IsOcean[index],
                distanceKm,
                mask.RadiusMeters);
            evaluations[index] = new DistanceMapEvaluation(evaluation, distanceKm);
        }

        return new DistanceBandGrid(cellsPerEdge, faceUvExtent, evaluations);
    }

    internal static ShorelineDistanceFields BuildDistanceFields(
        PlanetDefinition planet,
        int cellsPerEdge,
        double faceUvExtent)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var mask = MacroOceanLandMaskBuilder.Build(planet, cellsPerEdge, faceUvExtent);
        var landDistances = ComputeRealmDistances(mask, traverseOcean: false);
        var oceanDistances = ComputeRealmDistances(mask, traverseOcean: true);

        return new ShorelineDistanceFields(mask, landDistances, oceanDistances);
    }

    private static double[] ComputeRealmDistances(MacroOceanLandMask mask, bool traverseOcean)
    {
        var totalCells = mask.IsOcean.Length;
        var distances = new double[totalCells];
        Array.Fill(distances, UnreachableDistanceKilometers);

        var queue = new PriorityQueue<int, double>();
        for (var index = 0; index < totalCells; index++)
        {
            if (mask.IsOcean[index] != traverseOcean)
                continue;

            if (!IsShorelineSeed(mask, index))
                continue;

            distances[index] = 0d;
            queue.Enqueue(index, 0d);
        }

        while (queue.TryDequeue(out var currentIndex, out var currentDistance))
        {
            if (currentDistance > distances[currentIndex])
                continue;

            if (!TryResolveCellCoordinates(currentIndex, mask.CellsPerEdge, out var face, out var row, out var col))
                continue;

            ExpandNeighbors(mask, traverseOcean, distances, queue, currentIndex, currentDistance, face, row, col);
        }

        return distances;
    }

    private static bool IsShorelineSeed(MacroOceanLandMask mask, int index)
    {
        if (mask.IsOcean[index])
            return mask.TouchesLand[index];

        return mask.TouchesOcean[index];
    }

    private static void ExpandNeighbors(
        MacroOceanLandMask mask,
        bool traverseOcean,
        double[] distances,
        PriorityQueue<int, double> queue,
        int currentIndex,
        double currentDistance,
        CubeSphereFaceId face,
        int row,
        int col)
    {
        ReadOnlySpan<(int DeltaRow, int DeltaCol)> offsets =
        [
            (-1, 0),
            (1, 0),
            (0, -1),
            (0, 1),
        ];

        foreach (var (deltaRow, deltaCol) in offsets)
        {
            var neighborAddress = CoastalBandGridIndexing.ResolveNeighborAddress(
                face,
                row,
                col,
                deltaRow,
                deltaCol,
                mask.CellsPerEdge,
                mask.FaceUvExtent);
            if (!CoastalBandGridIndexing.TryResolveCellIndex(
                    neighborAddress.FaceId,
                    neighborAddress.U,
                    neighborAddress.V,
                    mask.CellsPerEdge,
                    mask.FaceUvExtent,
                    out var neighborIndex))
                continue;

            if (mask.IsOcean[neighborIndex] != traverseOcean)
                continue;

            var edgeKm = ComputeEdgeDistanceKilometers(
                mask.CellCenterDirections[currentIndex],
                mask.CellCenterDirections[neighborIndex],
                mask.RadiusMeters);
            var candidateDistance = currentDistance + edgeKm;
            if (candidateDistance >= distances[neighborIndex])
                continue;

            distances[neighborIndex] = candidateDistance;
            queue.Enqueue(neighborIndex, candidateDistance);
        }
    }

    private static double ComputeEdgeDistanceKilometers(
        Vector3D fromDirection,
        Vector3D toDirection,
        double radiusMeters)
    {
        var dot = Math.Clamp(Vector3D.Dot(fromDirection, toDirection), -1d, 1d);
        var angleRadians = Math.Acos(dot);
        return angleRadians * radiusMeters / 1_000d;
    }

    private static bool TryResolveCellCoordinates(
        int index,
        int cellsPerEdge,
        out CubeSphereFaceId face,
        out int row,
        out int col)
    {
        face = default;
        row = 0;
        col = 0;
        var cellsPerFace = cellsPerEdge * cellsPerEdge;
        if (index < 0 || index >= 6 * cellsPerFace)
            return false;

        var faceIndex = index / cellsPerFace;
        var faceOffset = index % cellsPerFace;
        row = faceOffset / cellsPerEdge;
        col = faceOffset % cellsPerEdge;
        face = (CubeSphereFaceId)faceIndex;
        return true;
    }
}
