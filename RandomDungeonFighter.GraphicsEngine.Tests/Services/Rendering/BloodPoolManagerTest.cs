using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public class BloodPoolManagerTest
{
    [Test]
    public void SpawnPool_creates_pool_at_position()
    {
        var mgr = new BloodPoolManager();
        var id = Guid.NewGuid();

        var pool = mgr.SpawnPool(id, 10f, 20f, 0, 0, 0.5, 0xFF0000FF, 1f, 0f);

        Assert.That(mgr.Pools, Has.Count.EqualTo(1));
        Assert.That(pool.WorldX, Is.EqualTo(10f));
        Assert.That(pool.WorldY, Is.EqualTo(20f));
        Assert.That(pool.InitialBloodLitres, Is.EqualTo(0.5));
    }

    [Test]
    public void Update_grows_pool_radius_proportional_to_drained_volume()
    {
        var mgr = new BloodPoolManager();
        var id = Guid.NewGuid();
        var pool = mgr.SpawnPool(id, 10f, 20f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);

        var results = new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, 0.1, 0.1, 0.9, 0xFF0000FF)
        };

        mgr.Update(results);

        Assert.That(pool.CurrentRadiusTiles, Is.GreaterThan(0f));
        Assert.That(pool.TotalDrainedLitres, Is.EqualTo(0.1));

        var radiusAfterSmallDrain = pool.CurrentRadiusTiles;

        var results2 = new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, 0.3, 0.4, 0.6, 0xFF0000FF)
        };

        mgr.Update(results2);

        Assert.That(pool.CurrentRadiusTiles, Is.GreaterThan(radiusAfterSmallDrain),
            "More blood drained should produce a larger pool");
    }

    [Test]
    public void Flow_extension_is_greater_than_radius()
    {
        var mgr = new BloodPoolManager();
        var id = Guid.NewGuid();
        var pool = mgr.SpawnPool(id, 10f, 20f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);

        var results = new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, 0.5, 0.5, 0.5, 0xFF0000FF)
        };

        mgr.Update(results);

        Assert.That(pool.FlowExtensionTiles, Is.GreaterThan(pool.CurrentRadiusTiles),
            "Pool should extend further in the flow direction");
    }

    [Test]
    public void Pool_is_marked_complete_when_remaining_is_zero()
    {
        var mgr = new BloodPoolManager();
        var id = Guid.NewGuid();
        var pool = mgr.SpawnPool(id, 10f, 20f, 0, 0, 0.1, 0xFF0000FF, 1f, 0f);

        var results = new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, 0.1, 0.1, 0.0, 0xFF0000FF)
        };

        mgr.Update(results);

        Assert.That(pool.IsDrainComplete, Is.True);
    }

    /// <summary>
    /// <see cref="BloodPoolManager.Update"/> assigns <see cref="BloodPoolEffect.TotalDrainedLitres"/>
    /// from <see cref="DrainTickResult.TotalDrainedLitres"/> (cumulative). Feeds that repeat the same
    /// per-tick volume as the total (creature wound drip bug) must not grow the pool.
    /// </summary>
    [Test]
    public void Update_monotonic_cumulative_TotalDrainedLitres_grows_pool_repeated_same_total_does_not()
    {
        var mgr = new BloodPoolManager();
        var id = Guid.NewGuid();
        var pool = mgr.SpawnPool(id, 10f, 20f, 0, 0, 10.0, 0xFF0000FF, 1f, 0f);

        const double tickLitres = 0.02;
        mgr.Update(new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, tickLitres, tickLitres, 1.0, 0xFF0000FF)
        });
        var radiusAfterFirstFeed = pool.CurrentRadiusTiles;

        mgr.Update(new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, tickLitres, tickLitres, 1.0, 0xFF0000FF)
        });

        Assert.That(pool.CurrentRadiusTiles, Is.EqualTo(radiusAfterFirstFeed).Within(1e-5f),
            "Non-cumulative TotalDrainedLitres must not increase pool radius");

        mgr.Update(new List<DrainTickResult>
        {
            new(id, 10f, 20f, 0, 0, tickLitres, tickLitres * 2, 1.0, 0xFF0000FF)
        });

        Assert.That(pool.CurrentRadiusTiles, Is.GreaterThan(radiusAfterFirstFeed),
            "Cumulative TotalDrainedLitres must increase pool radius");
    }

    [Test]
    public void Clear_removes_all_pools()
    {
        var mgr = new BloodPoolManager();
        mgr.SpawnPool(Guid.NewGuid(), 10f, 20f, 0, 0, 0.5, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(Guid.NewGuid(), 15f, 25f, 0, 0, 0.3, 0xFF0000FF, 0f, 1f);

        mgr.Clear();

        Assert.That(mgr.Pools, Is.Empty);
    }
}
