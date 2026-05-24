using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSphereNavigationPolicyTest
{
    [Test]
    public void ComputeSurfaceDistance_on_surface_is_zero()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var dist = GameSessionSphereNavigationPolicy.ComputeSurfaceDistance(0, 0, 10, sphere);
        Assert.That(dist, Is.EqualTo(0).Within(1e-6));
    }

    [Test]
    public void ComputeSurfaceDistance_inside_sphere_is_negative()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var dist = GameSessionSphereNavigationPolicy.ComputeSurfaceDistance(0, 0, 0, sphere);
        Assert.That(dist, Is.EqualTo(-10).Within(1e-6));
    }

    [Test]
    public void FindNearestSphere_picks_smallest_surface_distance()
    {
        var near = new SphereRegionShape(0, 0, 0, 5);
        var far = new SphereRegionShape(100, 0, 0, 5);
        var bounds = new RegionBounds(SegmentAddress.Origin, new SegmentAddress(200, 200, 200));
        var regions = new List<(Region, SphereRegionShape)>
        {
            (new Region(Guid.NewGuid(), "far", RegionType.CelestialBody, bounds, 1, shape: far), far),
            (new Region(Guid.NewGuid(), "near", RegionType.CelestialBody, bounds, 2, shape: near), near),
        };

        var result = GameSessionSphereNavigationPolicy.FindNearestSphere(0, 0, 5, regions);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.Sphere.Radius, Is.EqualTo(5));
        Assert.That(result.Value.SurfaceDistance, Is.EqualTo(0).Within(1e-6));
    }

    [Test]
    public void GetPlayerAbsolutePosition_space_mode_returns_space_coords()
    {
        var pos = GameSessionSphereNavigationPolicy.GetPlayerAbsolutePosition(
            spaceMode: true, spaceX: 1, spaceY: 2, spaceZ: 3,
            surfaceMode: false, sphereTheta: 0, spherePhi: 0, surfaceAltitude: 0,
            sphere: null, segmentSizeTiles: 64,
            new SegmentAddress(9, 9, 9), playerX: 0, playerY: 0, zSliceZ: double.NaN);

        Assert.That(pos, Is.EqualTo((1.0, 2.0, 3.0)));
    }

    [Test]
    public void GetPlayerAbsolutePosition_surface_mode_uses_sphere_angles()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var theta = Math.PI / 2;
        var phi = 0.0;
        var pos = GameSessionSphereNavigationPolicy.GetPlayerAbsolutePosition(
            spaceMode: false, spaceX: 0, spaceY: 0, spaceZ: 0,
            surfaceMode: true, sphereTheta: theta, spherePhi: phi, surfaceAltitude: 0,
            sphere, segmentSizeTiles: 64,
            new SegmentAddress(0, 0, 0), playerX: 0, playerY: 0, zSliceZ: double.NaN);

        Assert.That(pos.X, Is.EqualTo(10).Within(1e-4));
        Assert.That(pos.Y, Is.EqualTo(0).Within(1e-4));
        Assert.That(pos.Z, Is.EqualTo(0).Within(1e-4));
    }

    [Test]
    public void FindNearestSphere_empty_list_returns_null()
    {
        var result = GameSessionSphereNavigationPolicy.FindNearestSphere(0, 0, 0, []);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetPlayerAbsolutePosition_segment_mode_uses_local_tile_coords()
    {
        var pos = GameSessionSphereNavigationPolicy.GetPlayerAbsolutePosition(
            spaceMode: false, spaceX: 0, spaceY: 0, spaceZ: 0,
            surfaceMode: false, sphereTheta: 0, spherePhi: 0, surfaceAltitude: 0,
            sphere: null, segmentSizeTiles: 64,
            new SegmentAddress(2, 3, 4), playerX: 32f, playerY: 16f, zSliceZ: -2.5);

        Assert.That(pos.X, Is.EqualTo(2 + 32.0 / 64).Within(1e-6));
        Assert.That(pos.Y, Is.EqualTo(3 + 16.0 / 64).Within(1e-6));
        Assert.That(pos.Z, Is.EqualTo(-2.5).Within(1e-6));
    }
}
