using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Streaming;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class SurfaceStreamingPlanTest
{
    [Test]
    public void PredictionRetainsCurrentWindowAndPrioritizesActor()
    {
        var addressing=new CubeSphereChunkAddressing(6371000,1000);
        var p=PlanetCoordinates.FromSurface("p",6371000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var plan=SurfaceStreamingPlan.Create(addressing,p,new Vector3D(300,0,0),2,10);
        Assert.That(plan.Desired[0],Is.EqualTo(plan.Current));
        Assert.That(plan.Desired.All(plan.Retained.Contains),Is.True);
        Assert.That(plan.Desired.Distinct().Count(),Is.EqualTo(plan.Desired.Count));
        Assert.That(plan.Retained.Count,Is.LessThanOrEqualTo(98));
    }
}
