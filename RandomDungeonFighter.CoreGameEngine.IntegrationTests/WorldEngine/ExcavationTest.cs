using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class ExcavationTest
{
    [Test]
    public void OrderedEditsAndRetryAreDeterministic()
    {
        var p=MetricPosition.Origin("p");
        var ledger=new TerrainEdits("p");
        var cut=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,p,new(2,2,2));
        Assert.That(ledger.Commit(cut),Is.True);
        Assert.That(ledger.Commit(cut),Is.False);
        Assert.That(ledger.Snapshot().Apply(p,-5),Is.EqualTo(2));
        ledger.Commit(new(Guid.NewGuid(),EditKind.Add,BrushKind.Box,p,new(1,1,1)));
        Assert.That(ledger.Snapshot().Apply(p,-5),Is.EqualTo(-1));
    }

    [Test]
    public void PlaneMeshingProducesOnlyZeroCrossings()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var grid=DensityGrid.Sample(frame,new(-2,-2,-2),4,1,p=>frame.ToLocal(p).Y-.25);
        var mesh=MarchingCubes.Build(grid,new TerrainEdits("p").Snapshot());
        Assert.That(mesh.Indices.Length,Is.GreaterThan(0));
        Assert.That(mesh.Vertices.All(v=>Math.Abs(v.Y-.25)<1e-8),Is.True);
        Assert.That(mesh.Normals.All(n=>n.Y>.99),Is.True);
    }
}
