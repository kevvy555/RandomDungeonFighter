using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Spatial;

public static class PlanetCoordinates
{
    public static MetricPosition FromSurface(string frameId, double radius, CubeSphereSurfaceAddress address)
    {
        if (!double.IsFinite(radius) || radius <= 0 || radius + address.ElevationMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(radius));
        return MetricPosition.FromMetres(frameId, CubeSphereProjection.ToPlanetPosition(address, radius));
    }

    public static CubeSphereSurfaceAddress ToSurface(MetricPosition position, double radius)
    {
        if (!double.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        var p = position.ToMetres();
        var length = p.Length();
        if (length <= 1e-12) throw new ArgumentException("Planet centre has no surface address.", nameof(position));
        return CubeSphereProjection.FromUnitSphere(p / length, length - radius);
    }

    public static Vector3D RadialGravity(MetricPosition position, double surfaceGravity)
    {
        if (!double.IsFinite(surfaceGravity) || surfaceGravity < 0)
            throw new ArgumentOutOfRangeException(nameof(surfaceGravity));
        var p = position.ToMetres();
        return p.LengthSquared() <= 1e-24 ? default : p.Normalize() * -surfaceGravity;
    }
}

/// <summary>Double precision tangent space. Rendering adapters convert to floats only after projection.</summary>
public sealed class LocalPlanetFrame
{
    public MetricPosition Anchor { get; }
    public Vector3D East { get; }
    public Vector3D Up { get; }
    public Vector3D North { get; }

    public LocalPlanetFrame(string frameId, double radius, CubeSphereSurfaceAddress address)
    {
        Anchor = PlanetCoordinates.FromSurface(frameId, radius, address);
        (East, Up, North) = SurfaceTangentBasis.Compute(address);
    }

    public Vector3D ToLocal(MetricPosition position)
    {
        var d = position.RelativeTo(Anchor);
        return new(Vector3D.Dot(d, East), Vector3D.Dot(d, Up), Vector3D.Dot(d, North));
    }

    public MetricPosition ToWorld(Vector3D local) =>
        Anchor.Translate(East * local.X + Up * local.Y + North * local.Z);
}
