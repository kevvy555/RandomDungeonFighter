using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionMiningPolicyTest
{
    private static SphereRegionShape UnitSphere() => new(0, 0, 0, 10);

    [Test]
    public void IsTileInsideSphere_centre_tile_is_inside()
    {
        var sphere = UnitSphere();
        var seg = new SegmentAddress(0, 0, 0);
        Assert.That(GameSessionMiningPolicy.IsTileInsideSphere(sphere, seg, 32, 32, 64, 0), Is.True);
    }

    [Test]
    public void IsInsideSphereCrossSection_far_tile_outside_xy_disc_returns_false()
    {
        var sphere = UnitSphere();
        var seg = new SegmentAddress(100, 100, 0);
        Assert.That(GameSessionMiningPolicy.IsInsideSphereCrossSection(sphere, seg, 0, 0, 64, zSliceZ: 0), Is.False);
    }

    [Test]
    public void ResolveUndergroundDigTarget_maps_neighbour_segment_offset()
    {
        var playerSeg = new SegmentAddress(1, 2, 0);
        var target = GameSessionMiningPolicy.ResolveUndergroundDigTarget(playerSeg, 70, 5, 64, 0.5);
        Assert.That(target.TargetSeg.SegX, Is.EqualTo(2));
        Assert.That(target.LocalX, Is.EqualTo(6));
    }

    [Test]
    public void ComputeMiningHit_partial_damage_leaves_remaining_hp()
    {
        var hit = GameSessionMiningPolicy.ComputeMiningHit(5, 20, currentHp: 20, maxHp: 20);
        Assert.That(hit.VoxelBroken, Is.False);
        Assert.That(hit.RemainingHp, Is.EqualTo(15).Within(1e-6));
        Assert.That(hit.RemovedVolumeRaw, Is.GreaterThan(0));
    }

    [Test]
    public void ComputeMiningHit_breaking_damage_zeros_hp()
    {
        var hit = GameSessionMiningPolicy.ComputeMiningHit(25, 20, currentHp: 10, maxHp: 20);
        Assert.That(hit.VoxelBroken, Is.True);
        Assert.That(hit.RemainingHp, Is.EqualTo(0).Within(1e-6));
    }

    [Test]
    public void ResolveSurfaceDigGrid_detects_already_dug()
    {
        var sphere = UnitSphere();
        var dig = new CelestialBodyState();
        var grid = GameSessionMiningPolicy.ResolveSurfaceDigGrid(
            sphere, dig, 64, unwrappedPhi: 0.1, unwrappedTheta: 1.0, screenTileX: 32, screenTileY: 32);
        dig.SetSurfaceDug(grid.GridPhi, grid.GridTheta, grid.AbsX, grid.AbsY, grid.AbsZ);
        var again = GameSessionMiningPolicy.ResolveSurfaceDigGrid(
            sphere, dig, 64, 0.1, 1.0, 32, 32);
        Assert.That(again.AlreadyDug, Is.True);
    }
}
