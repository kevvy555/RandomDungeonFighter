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
    public void OriginalDensitySamplesAreSharedAcrossChunkBoundariesAndRevisions()
    {
        var cache=new BodyVolumeMeshCache();int calls=0;
        double Field(MetricPosition p){calls++;return p.ToMetres().Y+.25*p.ToMetres().X;}
        var p=MetricPosition.FromMetres("p",new(15.5,3.5,2.5));
        Assert.That(cache.SampleBase(p,Field),Is.EqualTo(7.375).Within(1e-9));
        var first=calls;cache.BeginBuild();
        Assert.That(cache.SampleBase(p,Field),Is.EqualTo(7.375).Within(1e-9));
        Assert.That(calls,Is.EqualTo(first));
        Assert.That(cache.SampleBase(p.Translate(new(1,0,0)),Field),Is.EqualTo(7.625).Within(1e-9));
        Assert.That(calls,Is.LessThan(first*2));
        cache.Clear();Assert.That(cache.BaseSampleCount,Is.Zero);
    }

    [Test]
    public void DensityWarmupUsesCanonicalSamplesAndReportsObservedInterpolationError()
    {
        var cache=new BodyVolumeMeshCache();
        double Field(MetricPosition p)=>p.ToMetres().Y+.25*p.ToMetres().X;
        var centre=MetricPosition.FromMetres("p",new(-15.5,3.5,2.5));
        var warm=cache.WarmBase(centre,Field,CancellationToken.None);
        Assert.That(warm.Samples,Is.EqualTo(343));
        Assert.That(cache.BaseSampleCount,Is.EqualTo(343));
        Assert.That(warm.ComparedSamples,Is.EqualTo(8));
        Assert.That(warm.MaxObservedErrorMetres,Is.EqualTo(0).Within(1e-9));
        int calls=0;
        double Count(MetricPosition p){calls++;return Field(p);}
        _=cache.SampleBase(centre,Count);
        Assert.That(calls,Is.Zero);
    }

    [Test]
    public void MeshCacheDoesNotReuseDifferentResolutionOrOriginalSurface()
    {
        var cache=new BodyVolumeMeshCache();
        var key=new BodyVolumeChunk("p",0,0,0);
        var index=new BodyVolumeEditIndex("p",new TerrainEdits("p").Snapshot());
        double Field(MetricPosition p)=>p.ToMetres().Y-5.25;
        var source=new object();cache.SetBaseSource(source);
        var coarse=cache.Get(key,index,Field,default,4);
        var fine=cache.Get(key,index,Field,default,.5);
        Assert.That(fine.Indices.Length,Is.GreaterThan(coarse.Indices.Length));
        Assert.That(cache.Get(key,index,Field,default,.5).Vertices,Is.SameAs(fine.Vertices));
        cache.SetBaseSource(new object());
        Assert.That(cache.Get(key,index,Field,default,.5).Vertices,Is.Not.SameAs(fine.Vertices));
    }

    [TestCase(.5)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(4)]
    public void AdjacentMeshesShareBoundaryPositionsAndNormals(double spacing)
    {
        var a=new BodyVolumeChunk("p",0,0,0);
        var index=new BodyVolumeEditIndex("p",new TerrainEdits("p").Snapshot());
        double Field(MetricPosition p)=>p.ToMetres().Y-4.25+.125*p.ToMetres().X;
        var left=MarchingCubes.BuildBodyChunk(a,index,Field,spacing:spacing);
        var right=MarchingCubes.BuildBodyChunk(a.Offset(1,0,0),index,Field,spacing:spacing);
        var l=left.Vertices.Select((v,i)=>(v,n:left.Normals[i])).Where(x=>x.v.X==16).Select(x=>(x.v.Y,x.v.Z,x.n)).Distinct();
        var rr=right.Vertices.Select((v,i)=>(v,n:right.Normals[i])).Where(x=>x.v.X==0).Select(x=>(x.v.Y,x.v.Z,x.n)).Distinct();
        Assert.That(l.Any(),Is.True);
        Assert.That(l,Is.EquivalentTo(rr));
    }
}
