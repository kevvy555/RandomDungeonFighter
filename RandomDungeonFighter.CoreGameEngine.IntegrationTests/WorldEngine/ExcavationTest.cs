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
    public void BrushAxesRemainPlanetLocal()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var brush=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Box,frame.Anchor,
            new(1,5,1),BrushBasis.FromFrame(frame));
        brush.Validate();
        Assert.That(brush.Distance(frame.ToWorld(new(0,4,0))),Is.LessThan(0));
        Assert.That(brush.Distance(frame.ToWorld(new(0,0,4))),Is.GreaterThan(0));
        var invalid=brush with {Basis=new(new(1,0,0),new(1,0,0),new(0,0,1))};
        Assert.Throws<ArgumentException>(()=>invalid.Validate());
    }

    [Test]
    public void HybridPartitionsCoverExactlyTheOriginalPlaneTriangles()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var grid=DensityGrid.Sample(frame,new(-4,-4,-4),8,1,p=>frame.ToLocal(p).Y-.25);
        var edits=new TerrainEdits("p").Snapshot();
        var full=MarchingCubes.Build(grid,edits);
        var hybrid=MarchingCubes.BuildHybrid(grid,edits);
        Assert.That(hybrid.Volume.Indices.Length,Is.GreaterThan(0));
        Assert.That(hybrid.HeightShell.Indices.Length,Is.GreaterThan(0));
        Assert.That(hybrid.PromotedColumns,Is.Zero);
        Assert.That(hybrid.Volume.Indices.Length+hybrid.HeightShell.Indices.Length,Is.EqualTo(full.Indices.Length));
        Assert.That(hybrid.Volume.Vertices.Concat(hybrid.HeightShell.Vertices),Is.EquivalentTo(full.Vertices));
    }

    [Test]
    public void SphereMeshNormalsFollowTheDensityGradient()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var grid=DensityGrid.Sample(frame,new(-4,-4,-4),8,1,p=>frame.ToLocal(p).LengthSquared()-6.25);
        var mesh=MarchingCubes.Build(grid,new TerrainEdits("p").Snapshot());
        Assert.That(mesh.Vertices.Length,Is.GreaterThan(0));
        for(int i=0;i<mesh.Vertices.Length;i++)
            Assert.That(Vector3D.Dot(mesh.Vertices[i].Normalize(),mesh.Normals[i]),Is.GreaterThan(.9));
    }

    [Test]
    public void EditBoundsReserveTheTransitionCollar()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var grid=DensityGrid.Sample(frame,new(-4,-4,-4),8,1,p=>frame.ToLocal(p).Y);
        var basis=BrushBasis.FromFrame(frame);
        var edit=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Capsule,frame.Anchor,new(1,2,1),basis);
        Assert.That(grid.ContainsEdit(edit),Is.True);
        Assert.That(grid.ContainsEdit(edit with {Centre=frame.ToWorld(new(0,1,0))}),Is.False);
        Assert.That(grid.ContainsEdit(edit with {Centre=frame.ToWorld(new(3,0,0))}),Is.False);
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
