using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionModePolicyTest
{
    [Test]
    public void HasDugTileNearEntry_true_when_centre_dug()
    {
        var dig = new CelestialBodyState();
        dig.SetDug(10, 10, 5);
        Assert.That(GameSessionModePolicy.HasDugTileNearEntry(dig, 10, 10, 5), Is.True);
    }

    [Test]
    public void ComputeDigEntryDepthSign_negative_for_north_pole_style()
    {
        Assert.That(GameSessionModePolicy.ComputeDigEntryDepthSign(-0.5), Is.EqualTo(-1));
        Assert.That(GameSessionModePolicy.ComputeDigEntryDepthSign(0.5), Is.EqualTo(1));
    }

    [Test]
    public void ComputeInwardEntryPoint_returns_segment_for_surface_angles()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var dig = new CelestialBodyState();
        var entry = GameSessionModePolicy.ComputeInwardEntryPoint(
            sphere, dig, 64, currentSurfaceEntryIndex: -1, sphereTheta: 1.0, spherePhi: 0.5);
        Assert.That(entry, Is.Not.Null);
        Assert.That(entry!.Value.AbsZ, Is.Not.EqualTo(0));
    }

    [Test]
    public void RecoverSurfaceAnglesFromWorldPosition_at_centre_uses_entry_angles()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var r = GameSessionModePolicy.RecoverSurfaceAnglesFromWorldPosition(
            sphere, seg, 0f, 0f, zSliceZ: 0, 64,
            digEntryTheta: 1.1, digEntryPhi: 2.2,
            digEntryUnwrappedPhi: 3.3, digEntryUnwrappedTheta: 4.4);
        Assert.That(r.SphereTheta, Is.EqualTo(1.1).Within(1e-6));
        Assert.That(r.SpherePhi, Is.EqualTo(2.2).Within(1e-6));
    }

    [Test]
    public void ShouldVoidBoundaryExit_true_when_probe_outside_and_not_dug()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 2);
        var dig = new CelestialBodyState();
        var seg = new SegmentAddress(0, 0, 0);
        Assert.That(GameSessionModePolicy.ShouldVoidBoundaryExit(
            undergroundMode: true, probeInsideSphere: false, dig, seg, 0, 0, 0, 64), Is.True);
    }

    [Test]
    public void ResolveDungeonEntryCoords_uses_index_when_valid()
    {
        var dig = new CelestialBodyState();
        dig.AddSurfaceEntryPosition(0.5, 1.0, 99, 88, 77, dungeonIndex: 0);
        var (x, y) = GameSessionModePolicy.ResolveDungeonEntryCoords(dig, currentSurfaceEntryIndex: 0, 0, 0);
        Assert.That(x, Is.EqualTo(99));
        Assert.That(y, Is.EqualTo(88));
    }
}
