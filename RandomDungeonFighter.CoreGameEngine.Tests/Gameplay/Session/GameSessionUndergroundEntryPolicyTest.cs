using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionUndergroundEntryPolicyTest
{
    [Test]
    public void CanEnterUnderground_requires_surface_dig()
    {
        var dig = new CelestialBodyState();
        Assert.That(GameSessionUndergroundEntryPolicy.CanEnterUnderground(true, dig), Is.False);
        dig.SetDug(0, 0, 0);
        Assert.That(GameSessionUndergroundEntryPolicy.CanEnterUnderground(true, dig), Is.True);
    }

    [Test]
    public void ResolveSurfaceEntryIndexForDescent_finds_nearest_when_unset()
    {
        var dig = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 20);
        dig.AddSurfaceEntryPosition(1.2, 0.8, 100, 100, 50, dungeonIndex: 0);

        var idx = GameSessionUndergroundEntryPolicy.ResolveSurfaceEntryIndexForDescent(
            -1, dig, sphere, 64, 1.2, 0.8);
        Assert.That(idx, Is.EqualTo(0));
    }

    [Test]
    public void CaptureEntryMetadata_stores_depth_sign_from_dir_z()
    {
        var meta = GameSessionUndergroundEntryPolicy.CaptureEntryMetadata(
            1, 2, 3, 4, new SegmentAddress(1, 2, 3), 10, 11, dirZ: -1, zSliceZ: 0.5);
        Assert.That(meta.DigEntryDepthSign, Is.EqualTo(-1));
        Assert.That(meta.DigEntrySegX, Is.EqualTo(1));
        Assert.That(meta.DigEntryZSlice, Is.EqualTo(0.5).Within(1e-6));
    }
}
