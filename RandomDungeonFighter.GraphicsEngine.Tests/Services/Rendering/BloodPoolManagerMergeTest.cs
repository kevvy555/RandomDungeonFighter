using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public class BloodPoolManagerMergeTest
{
    [Test]
    public void Overlapping_pools_merge_into_one()
    {
        var mgr = new BloodPoolManager();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();

        mgr.SpawnPool(idA, 10f, 10f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(idB, 10.2f, 10f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);

        var drainA = new List<DrainTickResult>
        {
            new(idA, 10f, 10f, 0, 0, 0.8, 0.8, 0.2, 0xFF0000FF)
        };
        var drainB = new List<DrainTickResult>
        {
            new(idB, 10.2f, 10f, 0, 0, 0.8, 0.8, 0.2, 0xFF0000FF)
        };

        mgr.Update(drainA);
        mgr.Update(drainB);

        Assert.That(mgr.Pools, Has.Count.EqualTo(1),
            "Two overlapping pools should merge into one");
    }

    [Test]
    public void Merged_pool_has_combined_volume()
    {
        var mgr = new BloodPoolManager();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();

        mgr.SpawnPool(idA, 10f, 10f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(idB, 10.1f, 10f, 0, 0, 0.5, 0xFF0000FF, 1f, 0f);

        mgr.Update(new List<DrainTickResult>
        {
            new(idA, 10f, 10f, 0, 0, 0.8, 0.8, 0.2, 0xFF0000FF)
        });
        mgr.Update(new List<DrainTickResult>
        {
            new(idB, 10.1f, 10f, 0, 0, 0.4, 0.4, 0.2, 0xFF0000FF)
        });

        Assert.That(mgr.Pools, Has.Count.EqualTo(1));
        var merged = mgr.Pools[0];
        Assert.That(merged.TotalDrainedLitres, Is.EqualTo(1.2).Within(0.01),
            "Merged pool should contain blood from both sources");
    }

    [Test]
    public void Distant_pools_do_not_merge()
    {
        var mgr = new BloodPoolManager();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();

        mgr.SpawnPool(idA, 10f, 10f, 0, 0, 0.5, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(idB, 20f, 20f, 0, 0, 0.5, 0xFF0000FF, 1f, 0f);

        mgr.Update(new List<DrainTickResult>
        {
            new(idA, 10f, 10f, 0, 0, 0.3, 0.3, 0.4, 0xFF0000FF)
        });
        mgr.Update(new List<DrainTickResult>
        {
            new(idB, 20f, 20f, 0, 0, 0.3, 0.3, 0.4, 0xFF0000FF)
        });

        Assert.That(mgr.Pools, Has.Count.EqualTo(2),
            "Pools far apart should not merge");
    }

    [Test]
    public void Different_depth_pools_do_not_merge()
    {
        var mgr = new BloodPoolManager();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();

        mgr.SpawnPool(idA, 10f, 10f, 0, 0, 1.0, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(idB, 10.1f, 10f, 1, 0, 1.0, 0xFF0000FF, 1f, 0f);

        mgr.Update(new List<DrainTickResult>
        {
            new(idA, 10f, 10f, 0, 0, 0.8, 0.8, 0.2, 0xFF0000FF)
        });
        mgr.Update(new List<DrainTickResult>
        {
            new(idB, 10.1f, 10f, 1, 0, 0.8, 0.8, 0.2, 0xFF0000FF)
        });

        Assert.That(mgr.Pools, Has.Count.EqualTo(2),
            "Pools on different depth levels should not merge");
    }

    [Test]
    public void Flow_extension_scales_with_volume()
    {
        var mgr = new BloodPoolManager();
        var idSmall = Guid.NewGuid();
        var idLarge = Guid.NewGuid();

        mgr.SpawnPool(idSmall, 0f, 0f, 0, 0, 0.1, 0xFF0000FF, 1f, 0f);
        mgr.SpawnPool(idLarge, 10f, 0f, 0, 0, 3.0, 0xFF0000FF, 1f, 0f);

        mgr.Update(new List<DrainTickResult>
        {
            new(idSmall, 0f, 0f, 0, 0, 0.05, 0.05, 0.5, 0xFF0000FF)
        });
        mgr.Update(new List<DrainTickResult>
        {
            new(idLarge, 10f, 0f, 0, 0, 2.0, 2.0, 0.33, 0xFF0000FF)
        });

        var small = mgr.Pools[0].LimbObjectId == idSmall ? mgr.Pools[0] : mgr.Pools[1];
        var large = mgr.Pools[0].LimbObjectId == idLarge ? mgr.Pools[0] : mgr.Pools[1];

        var smallFlowRatio = small.CurrentRadiusTiles > 0 ? small.FlowExtensionTiles / small.CurrentRadiusTiles : 0;
        var largeFlowRatio = large.CurrentRadiusTiles > 0 ? large.FlowExtensionTiles / large.CurrentRadiusTiles : 0;

        Assert.That(largeFlowRatio, Is.GreaterThan(smallFlowRatio),
            "Larger pools should have a higher flow extension ratio");
    }
}
