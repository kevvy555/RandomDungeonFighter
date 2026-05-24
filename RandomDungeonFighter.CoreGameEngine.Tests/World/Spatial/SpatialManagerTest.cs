using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Spatial;

[TestFixture]
public sealed class SpatialManagerTest
{
    [Test]
    public async Task Pipeline_session_spatial_resolves_sphere_regions()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        Assert.That(session.Spatial, Is.Not.Null);
        var spheres = session.Spatial!.FindAllSphereRegions();
        Assert.That(spheres.Count, Is.GreaterThan(0));
    }

    [Test]
    public void ResolveRegions_empty_roots_returns_empty_stack()
    {
        var mgr = new SpatialManager(42);
        var stack = mgr.ResolveRegions(SegmentAddress.Origin);
        Assert.That(stack, Is.Empty);
    }

    [Test]
    public void AddRootRegion_and_resolve_segment_inside_aabb()
    {
        var mgr = new SpatialManager(1);
        var bounds = new RegionBounds(SegmentAddress.Origin, new SegmentAddress(10, 10, 10));
        var region = new Region(Guid.NewGuid(), "test", RegionType.CelestialBody, bounds, derivedSeed: 1);
        mgr.AddRootRegion(region);
        var stack = mgr.ResolveRegions(new SegmentAddress(1, 1, 1));
        Assert.That(stack.Count, Is.EqualTo(1));
        Assert.That(stack[0].Name, Is.EqualTo("test"));
    }

    [Test]
    public void FindAllSphereRegions_collects_nested_spheres()
    {
        var mgr = new SpatialManager(2);
        var outerBounds = new RegionBounds(
            new SegmentAddress(-10, -10, -10),
            new SegmentAddress(10, 10, 10));
        var outer = new Region(Guid.NewGuid(), "galaxy", RegionType.Galaxy, outerBounds, derivedSeed: 2);
        var innerBounds = new RegionBounds(SegmentAddress.Origin, new SegmentAddress(5, 5, 5));
        _ = new Region(Guid.NewGuid(), "planet", RegionType.CelestialBody, innerBounds, derivedSeed: 3,
            parent: outer, shape: new SphereRegionShape(0, 0, 0, 5));
        mgr.AddRootRegion(outer);
        var spheres = mgr.FindAllSphereRegions();
        Assert.That(spheres.Count, Is.EqualTo(1));
        Assert.That(spheres[0].Sphere.Radius, Is.EqualTo(5).Within(1e-6));
    }
}
