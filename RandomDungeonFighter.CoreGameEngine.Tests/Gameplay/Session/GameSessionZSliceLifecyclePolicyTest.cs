using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionZSliceLifecyclePolicyTest
{
    [Test]
    public void NeedsInitialization_true_when_nan_and_spatial_present()
    {
        Assert.That(GameSessionZSliceLifecyclePolicy.NeedsInitialization(double.NaN, hasSpatialManager: true), Is.True);
        Assert.That(GameSessionZSliceLifecyclePolicy.NeedsInitialization(0.5, hasSpatialManager: true), Is.False);
    }

    [Test]
    public void ComputeZAfterTileDelta_steps_by_one_tile_height()
    {
        var z = GameSessionZSliceLifecyclePolicy.ComputeZAfterTileDelta(1.0, delta: 1, segmentSizeTiles: 64);
        Assert.That(z, Is.EqualTo(1.0 + 1.0 / 64).Within(1e-9));
    }

    [Test]
    public void ComputeZSegmentAddress_offsets_segment_z()
    {
        var seg = new SegmentAddress(0, 0, 2);
        var next = GameSessionZSliceLifecyclePolicy.ComputeZSegmentAddress(seg, currentSegZ: 2, newSegZ: 3);
        Assert.That(next.SegZ, Is.EqualTo(3));
    }

    [Test]
    public void CanPlayerRemainAtZ_centre_tile_inside_unit_sphere()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        Assert.That(
            GameSessionZSliceLifecyclePolicy.CanPlayerRemainAtZ(sphere, seg, 32, 32, newZ: 0, segmentSizeTiles: 64),
            Is.True);
    }
}
