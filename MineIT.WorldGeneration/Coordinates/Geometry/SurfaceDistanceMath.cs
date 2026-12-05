namespace MineIT.WorldGeneration.Coordinates.Geometry;

public static class SurfaceDistanceMath
{
    public const double MetersPerKilometer = 1_000d;

    public static double GreatCircleDistanceMeters(
        CubeSphereSurfaceAddress a,
        CubeSphereSurfaceAddress b,
        double radiusMeters)
    {
        var directionA = CubeSphereProjection.ToUnitSphere(a with { ElevationMeters = 0d });
        var directionB = CubeSphereProjection.ToUnitSphere(b with { ElevationMeters = 0d });
        var dot = Math.Clamp(Vector3D.Dot(directionA, directionB), -1d, 1d);
        var centralAngle = Math.Acos(dot);
        return radiusMeters * centralAngle;
    }

    public static double ToKilometers(double meters)
    {
        return meters / MetersPerKilometer;
    }
}
