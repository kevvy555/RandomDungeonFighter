using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class LabCavePlanTest
{
    [Test]
    public void RampConnectsSurfaceToBothRoomsAndLeavesSolidFloor()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var edits=new TerrainEdits("p");
        var candidate=edits.Propose(LabCavePlan.Create(frame));
        double Sample(Vector3D local)=>candidate.Apply(frame.ToWorld(local),local.Y);
        Assert.That(Sample(new(0,-1.5,2)),Is.GreaterThan(0));
        Assert.That(Sample(new(0,-5.5,-10)),Is.GreaterThan(0));
        Assert.That(Sample(new(4,-5.5,-12)),Is.GreaterThan(0));
        Assert.That(Sample(new(9,-5.5,-12)),Is.GreaterThan(0));
        Assert.That(Sample(new(0,-9,-12)),Is.LessThan(0));
        Assert.That(Sample(new(-8,-5.5,-12)),Is.LessThan(0));
    }
}
