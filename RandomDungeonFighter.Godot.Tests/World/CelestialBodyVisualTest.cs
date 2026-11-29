using Godot;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class CelestialBodyVisualTest
{
    [Test]
    public void VisualPreservesIdentityCenterAndPhysicalRadius()
    {
        var shape = new SphereRegionShape(-2.25, 3.5, 1.125, 2);
        var region = new Region(Guid.NewGuid(), "Moon", RegionType.CelestialBody, shape.BoundingBox, 71, shape: shape);
        var visual = CelestialBodyVisual.FromRegion(region, shape, 8);
        Assert.That(visual.Id, Is.EqualTo(region.Id));
        Assert.That(visual.Name, Is.EqualTo("Moon"));
        Assert.That(visual.RadiusTiles, Is.EqualTo(16));
        Assert.That(visual.Center, Is.EqualTo(new SpatialCoordinate(-3, 3, 1, 6, 4, 1)));
        var mapper = new RenderCoordinateMapper(visual.Center, 8);
        Assert.That(visual.RenderCenter(mapper), Is.EqualTo(Vector3.Zero));
        var position = SpatialCoordinateMath.Translate(visual.Center, 8, 18, 0, 0);
        Assert.That(visual.SurfaceDistance(position, 8), Is.EqualTo(2));
    }

    [Test]
    public void ColourIsStableAcrossRegionInstanceAndDisplayNameChanges()
    {
        var shape = new SphereRegionShape(0, 0, 0, 1);
        var region = new Region(Guid.NewGuid(), "Original", RegionType.CelestialBody, shape.BoundingBox, 71, shape: shape);
        var first = CelestialBodyVisual.FromRegion(region, shape, 8);
        region.Name = "Renamed";
        var second = CelestialBodyVisual.FromRegion(region, shape, 8);
        Assert.That(first.Color, Is.EqualTo(second.Color));
        Assert.That(second.Name, Is.EqualTo("Renamed"));
    }
}
