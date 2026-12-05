using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class DensityTileCacheTest
{
    [Test]
    public void TiledLatticeMatchesOriginalAndReusesBaseAfterEdit()
    {
        var frame=new LocalPlanetFrame("p",6371000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var min=new Vector3D(-3,-3,-3);
        var cache=new DensityTileCache(65536,3);
        int calls=0;
        double Field(MetricPosition p){calls++;return frame.ToLocal(p).Y-.2;}
        var a=cache.Sample(frame,min,6,1,Field);
        var count=calls;
        var b=cache.Sample(frame,min,6,1,Field);
        Assert.That(calls,Is.EqualTo(count));
        Assert.That(cache.Count,Is.EqualTo(8));
        var edits=new TerrainEdits("p");
        var expected=DensityGrid.Sample(frame,min,6,1,p=>frame.ToLocal(p).Y-.2);
        Assert.That(a.Evaluate(edits.Snapshot()),Is.EqualTo(expected.Evaluate(edits.Snapshot())));
        edits.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,frame.Anchor,new(1,1,1)));
        Assert.That(a.Evaluate(edits.Snapshot()),Is.EqualTo(b.Evaluate(edits.Snapshot())));
    }

    [Test]
    public void CacheEvictsWithoutChangingValues()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var cache=new DensityTileCache(216,2);
        var grid=cache.Sample(frame,new(-2,-2,-2),4,1,p=>frame.ToLocal(p).Y);
        Assert.That(cache.Bytes,Is.LessThanOrEqualTo(216));
        Assert.That(cache.Count,Is.EqualTo(1));
        Assert.That(grid.Evaluate(new TerrainEdits("p").Snapshot())[grid.Index(0,0,0)],Is.EqualTo(-2));
    }
}
