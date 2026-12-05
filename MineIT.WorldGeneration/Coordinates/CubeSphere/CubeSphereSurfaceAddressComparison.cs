using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Coordinates.CubeSphere;

/// <summary>
/// Equality for surface addresses under a physical distance tolerance.
/// </summary>
/// <remarks>
/// U and V are normalised over a cube face, so a raw UV epsilon means a different real distance
/// on every planet: a face half-edge is <c>pi/2 * radius</c>, which is about 10,000km on an
/// Earth-scale world but only 79km on a 50km test body. Callers therefore state the tolerance in
/// metres and it is converted here using the planet radius.
/// </remarks>
public static class CubeSphereSurfaceAddressComparison
{
    /// <summary>
    /// Distance below which two addresses are treated as naming the same point. One metre is
    /// three orders of magnitude inside the 1km scan cell, so neighbouring cells stay distinct
    /// while values that have round-tripped through float or through metres still match.
    /// </summary>
    public const double SamePointToleranceMeters = 1d;

    public static bool AreSamePoint(
        CubeSphereSurfaceAddress left,
        CubeSphereSurfaceAddress right,
        double planetRadiusMeters) =>
        IsWithinMeters(left, right, planetRadiusMeters, SamePointToleranceMeters);

    /// <summary>
    /// True when the two addresses are on the same face and within <paramref name="toleranceMeters"/>
    /// on each axis independently. The per-axis form makes a tolerance of half a cell width mean
    /// exactly "inside the same cell" rather than "inside a circle of that radius".
    /// </summary>
    public static bool IsWithinMeters(
        CubeSphereSurfaceAddress left,
        CubeSphereSurfaceAddress right,
        double planetRadiusMeters,
        double toleranceMeters)
    {
        if (left.FaceId != right.FaceId)
            return false;

        var halfEdgeMeters = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        if (halfEdgeMeters <= 0d)
            return left.U.Equals(right.U) && left.V.Equals(right.V);

        var toleranceUv = toleranceMeters / halfEdgeMeters;
        return Math.Abs(left.U - right.U) <= toleranceUv
            && Math.Abs(left.V - right.V) <= toleranceUv;
    }

    /// <summary>Null-tolerant overload: two absent addresses are the same point.</summary>
    public static bool AreSamePoint(
        CubeSphereSurfaceAddress? left,
        CubeSphereSurfaceAddress? right,
        double planetRadiusMeters)
    {
        if (left is null && right is null)
            return true;
        if (left is null || right is null)
            return false;

        return AreSamePoint(left.Value, right.Value, planetRadiusMeters);
    }
}
