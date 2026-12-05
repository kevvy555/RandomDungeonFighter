namespace MineIT.WorldGeneration.Coordinates.Geometry;

public static class SurfaceAddressMath
{
    /// <summary>
    /// Samples a uniformly distributed point on the unit sphere and projects it to a cube-sphere surface address.
    /// </summary>
    public static CubeSphereSurfaceAddress RandomAddressOnUnitSphere(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        // Marsaglia equal-area sphere sampling.
        var u = (random.NextDouble() * 2d) - 1d;
        var v = (random.NextDouble() * 2d) - 1d;
        var s = (u * u) + (v * v);
        while (s is >= 1d or <= 1e-12)
        {
            u = (random.NextDouble() * 2d) - 1d;
            v = (random.NextDouble() * 2d) - 1d;
            s = (u * u) + (v * v);
        }

        var factor = 2d * Math.Sqrt(1d - s);
        var direction = new Vector3D(u * factor, v * factor, 1d - (2d * s));
        return CubeSphereProjection.FromUnitSphere(direction.Normalize());
    }

    public static CubeSphereSurfaceAddress OffsetByMeters(
        CubeSphereSurfaceAddress origin,
        double eastMeters,
        double northMeters,
        double planetRadiusMeters)
    {
        var up = CubeSphereProjection.ToUnitSphere(origin with { ElevationMeters = 0d }).Normalize();
        var worldNorth = new Vector3D(0d, 1d, 0d);
        var east = Vector3D.Cross(worldNorth, up);

        if (east.LengthSquared() < 1e-10)
            east = Vector3D.Cross(new Vector3D(1d, 0d, 0d), up);

        east = east.Normalize();
        var north = Vector3D.Cross(up, east).Normalize();

        var originPosition = CubeSphereProjection.ToPlanetPosition(origin, planetRadiusMeters);
        var offsetPosition = originPosition
            + (east * eastMeters)
            + (north * northMeters);
        var direction = offsetPosition.Normalize();
        var elevationMeters = offsetPosition.Length() - planetRadiusMeters;
        return CubeSphereProjection.FromUnitSphere(direction, elevationMeters);
    }

    public static CubeSphereSurfaceAddress RandomOffsetWithinRadiusMeters(
        CubeSphereSurfaceAddress origin,
        Random random,
        double maxDistanceMeters,
        double planetRadiusMeters)
    {
        return RandomOffsetInAnnulusMeters(origin, random, 0d, maxDistanceMeters, planetRadiusMeters);
    }

    public static CubeSphereSurfaceAddress RandomOffsetInAnnulusMeters(
        CubeSphereSurfaceAddress origin,
        Random random,
        double minDistanceMeters,
        double maxDistanceMeters,
        double planetRadiusMeters)
    {
        var bearing = random.NextDouble() * Math.PI * 2d;
        var span = Math.Max(0d, maxDistanceMeters - minDistanceMeters);
        var distance = minDistanceMeters + (random.NextDouble() * span);
        var eastMeters = Math.Cos(bearing) * distance;
        var northMeters = Math.Sin(bearing) * distance;
        return OffsetByMeters(origin, eastMeters, northMeters, planetRadiusMeters);
    }

    public static CubeSphereSurfaceAddress OffsetByBearingMeters(
        CubeSphereSurfaceAddress origin,
        double bearingRadians,
        double distanceMeters,
        double planetRadiusMeters)
    {
        var eastMeters = Math.Cos(bearingRadians) * distanceMeters;
        var northMeters = Math.Sin(bearingRadians) * distanceMeters;
        return OffsetByMeters(origin, eastMeters, northMeters, planetRadiusMeters);
    }
}
