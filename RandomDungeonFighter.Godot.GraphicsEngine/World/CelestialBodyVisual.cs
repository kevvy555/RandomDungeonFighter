using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Read-only presentation data derived from the canonical sphere region.</summary>
public sealed record CelestialBodyVisual(Guid Id, string Name, int Seed, SpatialCoordinate Center,
    float RadiusTiles, Color Color)
{
    public static CelestialBodyVisual FromRegion(Region region, SphereRegionShape sphere, int segmentSize)
    {
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(sphere);
        var center = SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX, sphere.CenterY, sphere.CenterZ, segmentSize);
        var radius = (float)(sphere.Radius * segmentSize);
        if (!float.IsFinite(radius) || radius <= 0)
            throw new ArgumentOutOfRangeException(nameof(sphere));

        // The old renderer assigned each planet a different colour. Use the
        // deterministic region seed instead of process-randomized string hashing.
        uint hash = unchecked((uint)region.DerivedSeed * 2654435761u);
        var color = new Color((80 + (hash & 127)) / 255f,
            (80 + ((hash >> 8) & 127)) / 255f, (80 + ((hash >> 16) & 127)) / 255f);
        return new(region.Id, region.Name, region.DerivedSeed, center, radius, color);
    }

    public double SurfaceDistance(SpatialCoordinate position, int segmentSize)
    {
        var d = SpatialCoordinateMath.RelativeTo(position, Center, segmentSize);
        return Math.Sqrt(d.X*d.X + d.Y*d.Y + d.Z*d.Z) - RadiusTiles;
    }

    public Vector3 RenderCenter(RenderCoordinateMapper mapper) => mapper.ToRender(Center);
}
