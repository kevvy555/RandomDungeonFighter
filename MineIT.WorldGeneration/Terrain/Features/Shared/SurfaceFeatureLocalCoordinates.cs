
namespace MineIT.WorldGeneration.Terrain.Features.Shared;

public readonly record struct SurfaceFeatureLocalCoordinates(
    CubeSphereFaceId Face,
    double LocalXMeters,
    double LocalZMeters);

public static class SurfaceFeatureLocalCoordinatesConverter
{
    public static double GetFaceHalfEdgeMeters(double planetRadiusMeters)
    {
        return Math.PI * 0.5d * planetRadiusMeters;
    }

    public static SurfaceFeatureLocalCoordinates FromAddress(CubeSphereSurfaceAddress address, double planetRadiusMeters)
    {
        var halfEdge = GetFaceHalfEdgeMeters(planetRadiusMeters);
        return new SurfaceFeatureLocalCoordinates(
            address.FaceId,
            address.U * halfEdge,
            address.V * halfEdge);
    }

    public static CubeSphereSurfaceAddress ToAddress(SurfaceFeatureLocalCoordinates local, double planetRadiusMeters, double elevationMeters = 0d)
    {
        var halfEdge = GetFaceHalfEdgeMeters(planetRadiusMeters);
        return new CubeSphereSurfaceAddress(
            local.Face,
            local.LocalXMeters / halfEdge,
            local.LocalZMeters / halfEdge,
            elevationMeters);
    }
}
