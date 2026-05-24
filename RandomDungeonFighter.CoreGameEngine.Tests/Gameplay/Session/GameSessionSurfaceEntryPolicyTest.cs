using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSurfaceEntryPolicyTest
{
    [Test]
    public void FindNearestSurfaceEntryIndex_empty_entries_returns_zero()
    {
        var digState = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 10);

        var idx = GameSessionSurfaceEntryPolicy.FindNearestSurfaceEntryIndex(
            digState, sphere, segmentSizeTiles: 64, sphereTheta: 1.0, spherePhi: 0.5);

        Assert.That(idx, Is.EqualTo(0));
    }

    [Test]
    public void FindNearestSurfaceEntryIndex_picks_closest_entry()
    {
        var digState = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 20);
        var tileUnit = 1.0 / 64;
        var theta = 1.2;
        var phi = 0.8;
        var px = sphere.Radius * Math.Sin(theta) * Math.Cos(phi);
        var py = sphere.Radius * Math.Sin(theta) * Math.Sin(phi);
        var nearAbsX = (long)Math.Round(px / tileUnit);
        var nearAbsY = (long)Math.Round(py / tileUnit);

        digState.AddSurfaceEntryPosition(theta, phi, nearAbsX, nearAbsY, 50, dungeonIndex: 0);
        digState.AddSurfaceEntryPosition(0, 0, 9999, 9999, 50, dungeonIndex: 1);

        var idx = GameSessionSurfaceEntryPolicy.FindNearestSurfaceEntryIndex(
            digState, sphere, 64, theta, phi);

        Assert.That(idx, Is.EqualTo(0));
        Assert.That(digState.SurfaceEntryPositions[idx].DungeonIndex, Is.EqualTo(0));
    }

    [Test]
    public void ResolveSurfaceEntryDungeonIndex_not_surface_mode_returns_minus_one()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var digState = new CelestialBodyState();

        var idx = GameSessionSurfaceEntryPolicy.ResolveSurfaceEntryDungeonIndex(
            surfaceMode: false, sphere, digState, 64, 0, 0, 32, 32);

        Assert.That(idx, Is.EqualTo(-1));
    }

    [Test]
    public void AdvanceEntryIndex_wraps_forward_and_backward()
    {
        Assert.That(GameSessionSurfaceEntryPolicy.AdvanceEntryIndex(0, 1, 3), Is.EqualTo(1));
        Assert.That(GameSessionSurfaceEntryPolicy.AdvanceEntryIndex(0, -1, 3), Is.EqualTo(2));
        Assert.That(GameSessionSurfaceEntryPolicy.AdvanceEntryIndex(-1, 1, 3), Is.EqualTo(0));
    }

    [Test]
    public void BuildCycleResult_sets_spherical_coords_from_entry()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var entry = new GameSessionSurfaceEntryPolicy.SurfaceEntryPosition(
            Theta: 1.1, Phi: 0.5, AbsX: 0, AbsY: 0, AbsZ: 0, DungeonIndex: 2);
        var result = GameSessionSurfaceEntryPolicy.BuildCycleResult(
            entryIndex: 1, entry, sphere,
            currentSpherePhi: 0.1, currentSphereTheta: 1.0,
            unwrappedPhi: 0.1, unwrappedTheta: 1.0);

        Assert.That(result.EntryIndex, Is.EqualTo(1));
        Assert.That(result.SphereTheta, Is.EqualTo(1.1).Within(1e-6));
        Assert.That(result.SpherePhi, Is.EqualTo(0.5).Within(1e-6));
        Assert.That(result.WorldZ, Is.EqualTo(sphere.CenterZ + sphere.Radius * Math.Cos(1.1)).Within(1e-4));
    }

    [Test]
    public void ResolveSurfaceEntryDungeonIndex_no_matching_entry_returns_minus_one()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var digState = new CelestialBodyState();

        var idx = GameSessionSurfaceEntryPolicy.ResolveSurfaceEntryDungeonIndex(
            surfaceMode: true, sphere, digState, 64, 0, 0, 0, 0);

        Assert.That(idx, Is.EqualTo(-1));
    }
}
