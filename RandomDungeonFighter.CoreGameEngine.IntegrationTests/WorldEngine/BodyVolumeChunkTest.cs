using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class BodyVolumeChunkTest
{
    [Test]
    public void SignedCanonicalKeysShareExactBoundarySamples()
    {
        var p=MetricPosition.FromMetres("p",new(-.1,-1024.1,1024));
        var key=BodyVolumeChunk.At(p);
        Assert.That(key,Is.EqualTo(new BodyVolumeChunk("p",-1,-65,64)));
        Assert.That(key.Sample(16,3,4),Is.EqualTo(key.Offset(1,0,0).Sample(0,3,4)));
        Assert.That(BodyVolumeChunk.At(key.Origin),Is.EqualTo(key));
    }

    [Test]
    public void DistantSitesRemainSparseAndOrdered()
    {
        var ledger=new TerrainEdits("p");
        var a=MetricPosition.FromMetres("p",new(15,8,8));
        var b=a.Translate(new(1_000_000,0,0));
        ledger.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,a,new(3,3,3)));
        ledger.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,b,new(3,3,3)));
        ledger.Commit(new(Guid.NewGuid(),EditKind.Add,BrushKind.Sphere,a,new(1,1,1)));
        var index=new BodyVolumeEditIndex("p",ledger.Snapshot());
        Assert.That(index.IndexedChunks,Is.LessThan(32));
        Assert.That(index.Apply(a,-10),Is.EqualTo(-1));
        Assert.That(index.Apply(b,-10),Is.EqualTo(3));
        Assert.That(index.Apply(a.Translate(new(500_000,0,0)),-10),Is.EqualTo(-10));
    }

    [Test]
    public void AdjacentMeshesShareBoundaryPositionsAndNormals()
    {
        var a=new BodyVolumeChunk("p",0,0,0);
        var index=new BodyVolumeEditIndex("p",new TerrainEdits("p").Snapshot());
        double Field(MetricPosition p)=>p.ToMetres().Y-4.25+.1*p.ToMetres().X;
        var left=MarchingCubes.BuildBodyChunk(a,index,Field);
        var right=MarchingCubes.BuildBodyChunk(a.Offset(1,0,0),index,Field);
        var l=left.Vertices.Select((v,i)=>(v,n:left.Normals[i])).Where(x=>x.v.X==16).Select(x=>(x.v.Y,x.v.Z,x.n)).Distinct();
        var rr=right.Vertices.Select((v,i)=>(v,n:right.Normals[i])).Where(x=>x.v.X==0).Select(x=>(x.v.Y,x.v.Z,x.n)).Distinct();
        Assert.That(l.Any(),Is.True);
        Assert.That(l,Is.EquivalentTo(rr));
    }
}
