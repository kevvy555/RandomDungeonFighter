using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Streaming;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class PlanetLodPlanTest
{
    [Test]
    public void CompletePartitionWithinBudget()
    {
        var plan=PlanetLodPlan.Create(new Vector3D(0,0,6371200),6371000,60,9);
        Assert.That(plan.Leaves.Count,Is.LessThanOrEqualTo(60));
        foreach(var root in PlanetLodTile.Roots)
        {
            var leaves=plan.Leaves.Where(t=>t.Face==root.Face).ToArray();
            Assert.That(leaves.Sum(t=>Math.Pow(t.Bounds.Size,2)),Is.EqualTo(4d).Within(1e-10));
            foreach(var leaf in leaves)
            {
                var t=leaf;
                while(t.Level>0){t=t.Parent;Assert.That(plan.Retained.Contains(t),Is.True);Assert.That(plan.Leaves.Contains(t),Is.False);}
            }
        }
    }
    [Test]
    public void SkyBlendIsMonotonicAndAirlessIsDark()
    {
        Assert.That(AtmospherePresentation.SkyWeight(0,6371000,0),Is.Zero);
        Assert.That(AtmospherePresentation.SkyWeight(1000,6371000,1),Is.LessThan(AtmospherePresentation.SkyWeight(0,6371000,1)));
        Assert.That(AtmospherePresentation.SkyWeight(100000,6371000,1),Is.LessThan(.001));
    }
}
