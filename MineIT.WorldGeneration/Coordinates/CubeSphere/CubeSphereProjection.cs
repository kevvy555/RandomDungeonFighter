namespace MineIT.WorldGeneration.Coordinates.CubeSphere;

public static class CubeSphereProjection
{
    public static Vector3D ToUnitSphere(CubeSphereSurfaceAddress address)
    {
        var cubePoint = ToCubePoint(address.FaceId, address.U, address.V);
        return cubePoint.Normalize();
    }

    public static CubeSphereSurfaceAddress FromUnitSphere(Vector3D unitDirection, double elevationMeters = 0d)
    {
        var direction = unitDirection.Normalize();
        var absX = Math.Abs(direction.X);
        var absY = Math.Abs(direction.Y);
        var absZ = Math.Abs(direction.Z);

        if (absX >= absY && absX >= absZ)
        {
            return direction.X >= 0d
                ? FromCubePoint(CubeSphereFaceId.PositiveX, -direction.Z / absX, direction.Y / absX, elevationMeters)
                : FromCubePoint(CubeSphereFaceId.NegativeX, direction.Z / absX, direction.Y / absX, elevationMeters);
        }

        if (absY >= absX && absY >= absZ)
        {
            return direction.Y >= 0d
                ? FromCubePoint(CubeSphereFaceId.PositiveY, direction.X / absY, -direction.Z / absY, elevationMeters)
                : FromCubePoint(CubeSphereFaceId.NegativeY, direction.X / absY, direction.Z / absY, elevationMeters);
        }

        return direction.Z >= 0d
            ? FromCubePoint(CubeSphereFaceId.PositiveZ, direction.X / absZ, direction.Y / absZ, elevationMeters)
            : FromCubePoint(CubeSphereFaceId.NegativeZ, -direction.X / absZ, direction.Y / absZ, elevationMeters);
    }

    public static Vector3D ToPlanetPosition(CubeSphereSurfaceAddress address, double planetRadiusMeters)
    {
        var unitDirection = ToUnitSphere(address);
        var radius = planetRadiusMeters + address.ElevationMeters;
        return unitDirection * radius;
    }

    private static Vector3D ToCubePoint(CubeSphereFaceId faceId, double u, double v)
    {
        return faceId switch
        {
            CubeSphereFaceId.PositiveX => new Vector3D(1d, v, -u),
            CubeSphereFaceId.NegativeX => new Vector3D(-1d, v, u),
            CubeSphereFaceId.PositiveY => new Vector3D(u, 1d, -v),
            CubeSphereFaceId.NegativeY => new Vector3D(u, -1d, v),
            CubeSphereFaceId.PositiveZ => new Vector3D(u, v, 1d),
            CubeSphereFaceId.NegativeZ => new Vector3D(-u, v, -1d),
            _ => throw new ArgumentOutOfRangeException(nameof(faceId), faceId, "Unknown cube-sphere face."),
        };
    }

    private static CubeSphereSurfaceAddress FromCubePoint(
        CubeSphereFaceId faceId,
        double u,
        double v,
        double elevationMeters)
    {
        return new CubeSphereSurfaceAddress(faceId, u, v, elevationMeters);
    }
}
