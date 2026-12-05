using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

public readonly record struct TectonicPlateBoundaryEdgeSample(
    bool IsOnBoundary,
    int PlateAId,
    int PlateBId,
    PlateBoundaryKinematics Kinematics,
    MountainFormationType FormationType,
    TectonicPlateBoundarySegment? Segment);

/// <summary>
/// Detects Voronoi plate edges using the same <see cref="TectonicPlateLayout.ResolvePlateId"/> logic
/// as the Tectonic Plates globe view, so debug boundary lines align with plate color regions.
/// </summary>
public static class TectonicPlateBoundaryEdgeSampler
{
    public static TectonicPlateBoundaryEdgeSample Sample(PlanetDefinition planet, Vector3D unitDirection)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var layout = planet.TectonicLayout;
        if (layout.PlateCount < 2)
            return default;

        var normalized = unitDirection.Normalize();
        var centerPlateId = layout.ResolvePlateId(normalized);
        if (!TryFindNeighborPlateMismatch(planet, normalized, centerPlateId, out var neighborPlateId))
            return default;

        var segment = ResolveNearestSegment(layout, centerPlateId, neighborPlateId, normalized);
        return new TectonicPlateBoundaryEdgeSample(
            IsOnBoundary: true,
            PlateAId: Math.Min(centerPlateId, neighborPlateId),
            PlateBId: Math.Max(centerPlateId, neighborPlateId),
            Kinematics: segment?.Kinematics ?? PlateBoundaryKinematics.Transform,
            FormationType: segment?.FormationType ?? MountainFormationType.TransformRidge,
            Segment: segment);
    }

    public static bool IsOnPlateBoundary(PlanetDefinition planet, Vector3D unitDirection) =>
        Sample(planet, unitDirection).IsOnBoundary;

    public static Vector3D RefineToBoundary(PlanetDefinition planet, Vector3D unitDirection) =>
        RefineToBoundary(planet, unitDirection, plateAId: null, plateBId: null);

    public static Vector3D RefineToBoundary(
        PlanetDefinition planet,
        Vector3D unitDirection,
        int? plateAId,
        int? plateBId)
    {
        var normalized = unitDirection.Normalize();
        if (MatchesPlatePair(Sample(planet, normalized), plateAId, plateBId))
            return normalized;

        var address = CubeSphereProjection.FromUnitSphere(normalized, 0d);
        var (east, _, north) = SurfaceTangentBasis.Compute(address);
        const double maxOffsetRadians = 0.05d;
        const int steps = 32;
        Vector3D? best = null;
        var bestDistance = double.MaxValue;

        foreach (var axis in new[] { east, north })
        {
            for (var step = 1; step <= steps; step++)
            {
                var offsetRadians = (step / (double)steps) * maxOffsetRadians;
                foreach (var sign in new[] { 1d, -1d })
                {
                    var candidate = (normalized + (axis * (sign * offsetRadians))).Normalize();
                    var edge = Sample(planet, candidate);
                    if (!edge.IsOnBoundary || !MatchesPlatePair(edge, plateAId, plateBId))
                        continue;

                    var distance = 1d - Math.Abs(Vector3D.Dot(candidate, normalized));
                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    best = candidate;
                }
            }
        }

        return best ?? RefineToAnyBoundary(planet, normalized);
    }

    private static Vector3D RefineToAnyBoundary(
        PlanetDefinition planet,
        Vector3D unitDirection)
    {
        var normalized = unitDirection.Normalize();
        if (Sample(planet, normalized).IsOnBoundary)
            return normalized;

        var address = CubeSphereProjection.FromUnitSphere(normalized, 0d);
        var (east, _, north) = SurfaceTangentBasis.Compute(address);
        const double maxOffsetRadians = 0.08d;
        const int steps = 40;
        Vector3D? best = null;
        var bestDistance = double.MaxValue;

        foreach (var axis in new[] { east, north })
        {
            for (var step = 1; step <= steps; step++)
            {
                var offsetRadians = (step / (double)steps) * maxOffsetRadians;
                foreach (var sign in new[] { 1d, -1d })
                {
                    var candidate = (normalized + (axis * (sign * offsetRadians))).Normalize();
                    if (!Sample(planet, candidate).IsOnBoundary)
                        continue;

                    var distance = 1d - Math.Abs(Vector3D.Dot(candidate, normalized));
                    if (distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    best = candidate;
                }
            }
        }

        return best ?? normalized;
    }

    private static bool MatchesPlatePair(
        TectonicPlateBoundaryEdgeSample edge,
        int? plateAId,
        int? plateBId)
    {
        if (!edge.IsOnBoundary)
            return false;

        if (plateAId is null || plateBId is null)
            return true;

        return (edge.PlateAId == plateAId && edge.PlateBId == plateBId)
            || (edge.PlateAId == plateBId && edge.PlateBId == plateAId);
    }

    private static bool TryFindNeighborPlateMismatch(
        PlanetDefinition planet,
        Vector3D unitDirection,
        int centerPlateId,
        out int neighborPlateId)
    {
        neighborPlateId = centerPlateId;
        var address = CubeSphereProjection.FromUnitSphere(unitDirection, 0d);
        var (east, _, north) = SurfaceTangentBasis.Compute(address);
        const double neighborOffsetRadians = 0.0035d;

        foreach (var offset in new[] { east, north })
        {
            foreach (var sign in new[] { 1d, -1d })
            {
                var neighborDirection = (unitDirection + (offset * (sign * neighborOffsetRadians))).Normalize();
                var candidatePlateId = planet.TectonicLayout.ResolvePlateId(neighborDirection);
                if (candidatePlateId == centerPlateId)
                    continue;

                neighborPlateId = candidatePlateId;
                return true;
            }
        }

        return false;
    }

    private static TectonicPlateBoundarySegment? ResolveNearestSegment(
        TectonicPlateLayout layout,
        int plateAId,
        int plateBId,
        Vector3D unitDirection)
    {
        var orderedA = Math.Min(plateAId, plateBId);
        var orderedB = Math.Max(plateAId, plateBId);
        TectonicPlateBoundarySegment? nearest = null;
        var bestDistance = double.MaxValue;

        foreach (var segment in layout.Boundaries)
        {
            if (segment.PlateAId != orderedA || segment.PlateBId != orderedB)
                continue;

            var distance = TectonicPlateLayout.AngularDistanceToBoundary(unitDirection, segment.MidpointDirection);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            nearest = segment;
        }

        return nearest;
    }
}
