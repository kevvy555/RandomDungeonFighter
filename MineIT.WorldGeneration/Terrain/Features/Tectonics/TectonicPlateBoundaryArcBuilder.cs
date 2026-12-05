namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

/// <summary>
/// Builds continuous boundary arcs by tracing the actual borders between Voronoi plate
/// regions. Boundary points are detected on a uniform sphere grid (wherever adjacent grid
/// cells resolve to different plates), bucketed by plate pair, chained into ordered
/// polylines, and split into single-kinematics arcs so each arc aligns with the boundary
/// lines rendered by <see cref="TectonicPlateBoundaryEdgeSampler"/>.
/// </summary>
public static class TectonicPlateBoundaryArcBuilder
{
    private const int ColatitudeSteps = 180;
    private const int LongitudeSteps = 360;
    private const int RefinementIterations = 24;

    private static readonly double SpacingRadians = Math.PI / ColatitudeSteps;
    private static readonly double DuplicateAngularThreshold = SpacingRadians * 0.4d;
    private static readonly double MaxChainGapRadians = SpacingRadians * 3.0d;

    public static IReadOnlyList<TectonicPlateBoundaryArc> Build(
        TectonicPlateLayout layout,
        int voronoiSeed,
        double planetRadiusMeters)
    {
        ArgumentNullException.ThrowIfNull(layout);

        if (layout.PlateCount < 2)
            return Array.Empty<TectonicPlateBoundaryArc>();

        var pointsByPair = DetectBoundaryPointsByPair(layout);
        if (pointsByPair.Count == 0)
            return Array.Empty<TectonicPlateBoundaryArc>();

        var arcs = new List<TectonicPlateBoundaryArc>();
        var arcId = 0;
        foreach (var (pair, points) in pointsByPair.OrderBy(entry => entry.Key.PlateAId).ThenBy(entry => entry.Key.PlateBId))
        {
            var chains = ChainIntoPolylines(points);
            var pairSegments = layout.Boundaries
                .Where(segment => segment.PlateAId == pair.PlateAId && segment.PlateBId == pair.PlateBId)
                .ToList();

            foreach (var chain in chains)
            {
                foreach (var arc in SplitChainIntoArcs(layout, pair, pairSegments, chain, planetRadiusMeters, ref arcId))
                    arcs.Add(arc);
            }
        }

        return arcs;
    }

    private static Dictionary<PlatePair, List<Vector3D>> DetectBoundaryPointsByPair(TectonicPlateLayout layout)
    {
        var plateGrid = new int[ColatitudeSteps, LongitudeSteps];
        var directions = new Vector3D[ColatitudeSteps, LongitudeSteps];
        for (var row = 0; row < ColatitudeSteps; row++)
        {
            var colatitude = Math.PI * ((row + 0.5d) / ColatitudeSteps);
            for (var col = 0; col < LongitudeSteps; col++)
            {
                var longitude = 2d * Math.PI * (col / (double)LongitudeSteps);
                var direction = SphericalDirection(colatitude, longitude);
                directions[row, col] = direction;
                plateGrid[row, col] = layout.ResolvePlateId(direction);
            }
        }

        var pointsByPair = new Dictionary<PlatePair, List<Vector3D>>();
        for (var row = 0; row < ColatitudeSteps; row++)
        {
            for (var col = 0; col < LongitudeSteps; col++)
            {
                var plateId = plateGrid[row, col];

                var eastCol = (col + 1) % LongitudeSteps;
                if (plateGrid[row, eastCol] != plateId)
                {
                    AddCrossing(
                        layout,
                        pointsByPair,
                        directions[row, col],
                        directions[row, eastCol],
                        plateId,
                        plateGrid[row, eastCol]);
                }

                if (row + 1 < ColatitudeSteps && plateGrid[row + 1, col] != plateId)
                {
                    AddCrossing(
                        layout,
                        pointsByPair,
                        directions[row, col],
                        directions[row + 1, col],
                        plateId,
                        plateGrid[row + 1, col]);
                }
            }
        }

        return pointsByPair;
    }

    private static void AddCrossing(
        TectonicPlateLayout layout,
        Dictionary<PlatePair, List<Vector3D>> pointsByPair,
        Vector3D insideDirection,
        Vector3D outsideDirection,
        int insidePlateId,
        int outsidePlateId)
    {
        var boundaryDirection = RefineCrossing(layout, insideDirection, outsideDirection, insidePlateId);
        var pair = new PlatePair(
            Math.Min(insidePlateId, outsidePlateId),
            Math.Max(insidePlateId, outsidePlateId));

        if (!pointsByPair.TryGetValue(pair, out var points))
        {
            points = new List<Vector3D>();
            pointsByPair[pair] = points;
        }

        points.Add(boundaryDirection);
    }

    private static Vector3D RefineCrossing(
        TectonicPlateLayout layout,
        Vector3D insideDirection,
        Vector3D outsideDirection,
        int insidePlateId)
    {
        var inside = insideDirection;
        var outside = outsideDirection;
        for (var iteration = 0; iteration < RefinementIterations; iteration++)
        {
            var mid = Slerp(inside, outside, 0.5d);
            if (layout.ResolvePlateId(mid) == insidePlateId)
                inside = mid;
            else
                outside = mid;
        }

        return Slerp(inside, outside, 0.5d);
    }

    private static List<List<Vector3D>> ChainIntoPolylines(List<Vector3D> rawPoints)
    {
        var points = DeduplicatePoints(rawPoints);
        points.Sort(CompareDirections);

        var chains = new List<List<Vector3D>>();
        var used = new bool[points.Count];
        var usedCount = 0;

        while (usedCount < points.Count)
        {
            var startIndex = -1;
            for (var index = 0; index < points.Count; index++)
            {
                if (!used[index])
                {
                    startIndex = index;
                    break;
                }
            }

            used[startIndex] = true;
            usedCount++;
            var chain = new LinkedList<Vector3D>();
            chain.AddFirst(points[startIndex]);

            var growing = true;
            while (growing)
            {
                var head = chain.First!.Value;
                var tail = chain.Last!.Value;
                var bestIndex = -1;
                var bestDistance = double.MaxValue;
                var attachToTail = true;

                for (var index = 0; index < points.Count; index++)
                {
                    if (used[index])
                        continue;

                    var candidate = points[index];
                    var tailDistance = AngularDistanceRadians(tail, candidate);
                    if (tailDistance < bestDistance)
                    {
                        bestDistance = tailDistance;
                        bestIndex = index;
                        attachToTail = true;
                    }

                    var headDistance = AngularDistanceRadians(head, candidate);
                    if (headDistance < bestDistance)
                    {
                        bestDistance = headDistance;
                        bestIndex = index;
                        attachToTail = false;
                    }
                }

                if (bestIndex < 0 || bestDistance > MaxChainGapRadians)
                {
                    growing = false;
                    continue;
                }

                if (attachToTail)
                    chain.AddLast(points[bestIndex]);
                else
                    chain.AddFirst(points[bestIndex]);

                used[bestIndex] = true;
                usedCount++;
            }

            chains.Add(chain.ToList());
        }

        return chains;
    }

    private static List<Vector3D> DeduplicatePoints(List<Vector3D> rawPoints)
    {
        var deduplicated = new List<Vector3D>(rawPoints.Count);
        foreach (var point in rawPoints)
        {
            var isDuplicate = false;
            foreach (var kept in deduplicated)
            {
                if (AngularDistanceRadians(point, kept) < DuplicateAngularThreshold)
                {
                    isDuplicate = true;
                    break;
                }
            }

            if (!isDuplicate)
                deduplicated.Add(point);
        }

        return deduplicated;
    }

    private static IEnumerable<TectonicPlateBoundaryArc> SplitChainIntoArcs(
        TectonicPlateLayout layout,
        PlatePair pair,
        IReadOnlyList<TectonicPlateBoundarySegment> pairSegments,
        IReadOnlyList<Vector3D> chain,
        double planetRadiusMeters,
        ref int arcId)
    {
        if (chain.Count < 2)
            return Array.Empty<TectonicPlateBoundaryArc>();

        var plateA = layout.Plates[pair.PlateAId];
        var plateB = layout.Plates[pair.PlateBId];

        var vertexKinematics = new PlateBoundaryKinematics[chain.Count];
        var vertexSegments = new TectonicPlateBoundarySegment?[chain.Count];
        for (var index = 0; index < chain.Count; index++)
        {
            var segment = FindNearestSegment(pairSegments, chain[index]);
            vertexSegments[index] = segment;
            vertexKinematics[index] = segment?.Kinematics
                ?? ClassifyKinematics(plateA, plateB, chain[index]);
        }

        var arcs = new List<TectonicPlateBoundaryArc>();
        var runStart = 0;
        for (var index = 1; index <= chain.Count; index++)
        {
            var atBreak = index == chain.Count || vertexKinematics[index] != vertexKinematics[runStart];
            if (!atBreak)
                continue;

            // Include the transition vertex so consecutive arcs stay geometrically continuous.
            var runEnd = index == chain.Count ? index - 1 : index;
            var directions = new List<Vector3D>();
            for (var vertex = runStart; vertex <= runEnd; vertex++)
                directions.Add(chain[vertex]);

            if (directions.Count >= 2)
            {
                var arc = CreateArc(
                    layout,
                    pair,
                    plateA,
                    plateB,
                    vertexKinematics[runStart],
                    vertexSegments,
                    runStart,
                    runEnd,
                    directions,
                    planetRadiusMeters,
                    arcId);
                arcs.Add(arc);
                arcId++;
            }

            runStart = index;
        }

        return arcs;
    }

    private static TectonicPlateBoundaryArc CreateArc(
        TectonicPlateLayout layout,
        PlatePair pair,
        TectonicPlateCell plateA,
        TectonicPlateCell plateB,
        PlateBoundaryKinematics kinematics,
        IReadOnlyList<TectonicPlateBoundarySegment?> vertexSegments,
        int runStart,
        int runEnd,
        IReadOnlyList<Vector3D> directions,
        double planetRadiusMeters,
        int arcId)
    {
        var representative = vertexSegments[(runStart + runEnd) / 2];
        var formation = representative?.FormationType
            ?? MapFormationType(kinematics, plateA.CrustType, plateB.CrustType);
        var boundaryStress = representative?.BoundaryStress ?? layout.MountainStrengthNorm;
        var suppressLandSpines = representative?.SuppressLandSpines
            ?? (kinematics == PlateBoundaryKinematics.Divergent
                && plateA.CrustType == PlateCrustType.Oceanic
                && plateB.CrustType == PlateCrustType.Oceanic);
        var tangents = ComputeTangentDirections(directions);
        var arcLengthMeters = TectonicBoundaryArcSampler.ComputeArcLengthMeters(directions, planetRadiusMeters);

        return new TectonicPlateBoundaryArc(
            arcId,
            pair.PlateAId,
            pair.PlateBId,
            kinematics,
            formation,
            boundaryStress,
            suppressLandSpines,
            directions,
            tangents,
            arcLengthMeters);
    }

    private static TectonicPlateBoundarySegment? FindNearestSegment(
        IReadOnlyList<TectonicPlateBoundarySegment> pairSegments,
        Vector3D direction)
    {
        TectonicPlateBoundarySegment? nearest = null;
        var bestDistance = double.MaxValue;
        foreach (var segment in pairSegments)
        {
            var distance = TectonicPlateLayout.AngularDistanceToBoundary(direction, segment.MidpointDirection);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            nearest = segment;
        }

        return nearest;
    }

    private static PlateBoundaryKinematics ClassifyKinematics(
        TectonicPlateCell plateA,
        TectonicPlateCell plateB,
        Vector3D midpoint)
    {
        var relativeMotion = plateB.MotionDirection - plateA.MotionDirection;
        var convergence = Vector3D.Dot(relativeMotion, midpoint);
        if (convergence > 0.08d)
            return PlateBoundaryKinematics.Convergent;
        if (convergence < -0.08d)
            return PlateBoundaryKinematics.Divergent;

        return PlateBoundaryKinematics.Transform;
    }

    private static MountainFormationType MapFormationType(
        PlateBoundaryKinematics kinematics,
        PlateCrustType crustA,
        PlateCrustType crustB)
    {
        if (kinematics == PlateBoundaryKinematics.Divergent)
            return MountainFormationType.RiftShoulder;

        if (kinematics == PlateBoundaryKinematics.Transform)
            return MountainFormationType.TransformRidge;

        if (crustA == PlateCrustType.Continental && crustB == PlateCrustType.Continental)
            return MountainFormationType.ContinentalCollision;

        if (crustA == PlateCrustType.Oceanic && crustB == PlateCrustType.Oceanic)
            return MountainFormationType.IslandArc;

        return MountainFormationType.VolcanicArc;
    }

    private static IReadOnlyList<Vector3D> ComputeTangentDirections(IReadOnlyList<Vector3D> directions)
    {
        if (directions.Count == 0)
            return Array.Empty<Vector3D>();

        var tangents = new List<Vector3D>(directions.Count);
        for (var index = 0; index < directions.Count; index++)
        {
            var previous = directions[Math.Max(index - 1, 0)];
            var next = directions[Math.Min(index + 1, directions.Count - 1)];
            var tangent = (next - previous).Normalize();
            if (tangent.LengthSquared() <= 1e-12)
                tangent = Vector3D.Cross(directions[index], new Vector3D(0d, 1d, 0d)).Normalize();

            tangents.Add(tangent);
        }

        return tangents;
    }

    private static Vector3D SphericalDirection(double colatitude, double longitude)
    {
        var sinColatitude = Math.Sin(colatitude);
        return new Vector3D(
            sinColatitude * Math.Cos(longitude),
            Math.Cos(colatitude),
            sinColatitude * Math.Sin(longitude)).Normalize();
    }

    private static int CompareDirections(Vector3D left, Vector3D right)
    {
        var compareY = left.Y.CompareTo(right.Y);
        if (compareY != 0)
            return compareY;

        var compareX = left.X.CompareTo(right.X);
        if (compareX != 0)
            return compareX;

        return left.Z.CompareTo(right.Z);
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

    private static double AngularDistanceRadians(Vector3D from, Vector3D to) =>
        Math.Acos(Math.Clamp(Vector3D.Dot(from.Normalize(), to.Normalize()), -1d, 1d));

    private readonly record struct PlatePair(int PlateAId, int PlateBId);
}
