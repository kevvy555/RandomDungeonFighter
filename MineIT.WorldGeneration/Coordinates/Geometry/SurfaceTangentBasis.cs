namespace MineIT.WorldGeneration.Coordinates.Geometry;

public static class SurfaceTangentBasis
{
    public static (Vector3D East, Vector3D Up, Vector3D North) Compute(CubeSphereSurfaceAddress anchor)
    {
        var up = CubeSphereProjection.ToUnitSphere(anchor with { ElevationMeters = 0d }).Normalize();
        var worldNorth = new Vector3D(0d, 1d, 0d);
        var east = Vector3D.Cross(worldNorth, up);

        if (east.LengthSquared() < 1e-10)
            east = Vector3D.Cross(new Vector3D(1d, 0d, 0d), up);

        east = east.Normalize();
        var north = Vector3D.Cross(up, east).Normalize();
        return (east, up, north);
    }
}
