using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningSwingRayPolicyTest
{
    [Test]
    public void SampleMiningContacts_stops_at_first_blocking_tile_per_ray()
    {
        var hits = MiningSwingRayPolicy.SampleMiningContacts(
            originX: 10.5f,
            originY: 10.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 1,
            isBlocking: (x, y) => (x == 12 || x == 13) && y == 10);

        Assert.That(hits, Has.Count.EqualTo(1));
        Assert.That(hits[0].AbsX, Is.EqualTo(12));
        Assert.That(hits[0].AbsY, Is.EqualTo(10));
    }

    [Test]
    public void SampleMiningContacts_seam_can_hit_two_adjacent_tiles()
    {
        var hits = MiningSwingRayPolicy.SampleMiningContacts(
            originX: 10.5f,
            originY: 10.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 9,
            isBlocking: (x, y) => x == 12 && (y == 10 || y == 11));

        Assert.That(hits, Has.Count.EqualTo(2));
        Assert.That(hits.Exists(h => h.AbsX == 12 && h.AbsY == 10), Is.True);
        Assert.That(hits.Exists(h => h.AbsX == 12 && h.AbsY == 11), Is.True);
    }

    [Test]
    public void ComputeAdaptiveRayCount_increases_with_reach()
    {
        var small = MiningSwingRayPolicy.ComputeAdaptiveRayCount(1.0f);
        var medium = MiningSwingRayPolicy.ComputeAdaptiveRayCount(2.0f);
        var large = MiningSwingRayPolicy.ComputeAdaptiveRayCount(4.5f);

        Assert.That(medium, Is.GreaterThan(small));
        Assert.That(large, Is.GreaterThan(medium));
    }

    [TestCase(1.0f, 10f)]
    [TestCase(2.0f, 14f)]
    [TestCase(4.5f, 22f)]
    public void ComputeAdaptiveFanHalfAngleDeg_scales_with_reach(float reach, float expectedDeg)
    {
        Assert.That(MiningSwingRayPolicy.ComputeAdaptiveFanHalfAngleDeg(reach), Is.EqualTo(expectedDeg));
    }

    [Test]
    public void ComputeWeaponReachTiles_clamps_from_part_height_metres()
    {
        Assert.That(MiningSwingRayPolicy.ComputeWeaponReachTiles(0), Is.EqualTo(1.5f).Within(0.01f));
        var manyMetres = MiningSwingRayPolicy.ComputeWeaponReachTiles(50);
        Assert.That(manyMetres, Is.EqualTo(6f).Within(0.01f));
    }

    [Test]
    public void SampleMiningContacts_is_deterministically_ordered()
    {
        var blocking = (Func<long, long, bool>)((x, y) => (x == 22 && (y == 20 || y == 21)) || (x == 23 && y == 20));
        var first = MiningSwingRayPolicy.SampleMiningContacts(20.5f, 20.5f, new Vector2(1f, 0f), 4f, 9, blocking);
        var second = MiningSwingRayPolicy.SampleMiningContacts(20.5f, 20.5f, new Vector2(1f, 0f), 4f, 9, blocking);

        Assert.That(first.Count, Is.EqualTo(second.Count));
        for (var i = 0; i < first.Count; i++)
        {
            Assert.That(first[i].AbsX, Is.EqualTo(second[i].AbsX));
            Assert.That(first[i].AbsY, Is.EqualTo(second[i].AbsY));
            Assert.That(first[i].HitCount, Is.EqualTo(second[i].HitCount));
        }
    }

    [Test]
    public void TraceFirstBlockingVoxel_returns_first_solid_tile_along_ray()
    {
        var hit = MiningSwingRayPolicy.TraceFirstBlockingVoxel(
            10.5f, 10.5f, new Vector2(1f, 0f), 0.28f, 4f, 0.08f,
            (x, y) => x == 12 && y == 10);

        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Value.AbsX, Is.EqualTo(12));
        Assert.That(hit.Value.AbsY, Is.EqualTo(10));
        Assert.That(hit.Value.Distance, Is.GreaterThan(0.2f));
    }

    [Test]
    public void Rotate_rotates_unit_vector()
    {
        var rotated = MiningSwingRayPolicy.Rotate(new Vector2(1f, 0f), MathF.PI * 0.5f);
        Assert.That(rotated.X, Is.EqualTo(0f).Within(0.01f));
        Assert.That(rotated.Y, Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void SampleMiningContacts_records_miss_rays_in_trace_sink()
    {
        var traces = new List<MiningSwingRayPolicy.MiningRayTrace>();
        _ = MiningSwingRayPolicy.SampleMiningContacts(
            0.5f, 0.5f, new Vector2(1f, 0f), 2f, 1, (_, _) => false, traces);

        Assert.That(traces, Has.Count.EqualTo(1));
        Assert.That(traces[0].Hit, Is.False);
    }
}
