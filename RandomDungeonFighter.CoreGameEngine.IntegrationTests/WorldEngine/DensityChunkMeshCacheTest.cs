using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class DensityChunkMeshCacheTest
{
    [Test]
    public void IdenticalHaloReusesGeometryButPublishesNewRevision()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var grid=DensityGrid.Sample(frame,new(-16,-16,-16),32,1,p=>frame.ToLocal(p).Y-.25);
        var cache=new DensityChunkMeshCache();
        var ledger=new TerrainEdits("p");
        var first=MarchingCubes.BuildHybrid(grid,ledger.Snapshot(),cache:cache);
        Assert.That(cache.Misses,Is.EqualTo(8));
        ledger.Reset();
        var again=MarchingCubes.BuildHybrid(grid,ledger.Snapshot(),cache:cache);
        Assert.That(cache.Hits,Is.EqualTo(8));
        Assert.That(again.Volume.Vertices,Is.EqualTo(first.Volume.Vertices));
        Assert.That(again.Volume.Revision,Is.EqualTo(ledger.Revision));
        ledger.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,frame.Anchor,new(2,2,2)));
        var modified=MarchingCubes.BuildHybrid(grid,ledger.Snapshot(),cache:cache);
        var uncached=MarchingCubes.BuildHybrid(grid,ledger.Snapshot());
        Assert.That(cache.Misses,Is.GreaterThan(0));
        Assert.That(modified.Volume.Vertices,Is.EqualTo(uncached.Volume.Vertices));
        Assert.That(modified.Volume.Normals,Is.EqualTo(uncached.Volume.Normals));
    }

    [Test]
    public void DecimalLatticeCoordinatesAgreeExactlyAcrossExpansion()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var a=ExcavationExtent.Initial(16,.3);
        var b=a with {X=a.X-16,Cells=32};
        var cache=new DensityTileCache();
        var first=cache.Sample(frame,a.Min,a.Cells,a.Spacing,p=>frame.ToLocal(p).Y,lattice:a);
        var second=cache.Sample(frame,b.Min,b.Cells,b.Spacing,p=>frame.ToLocal(p).Y,lattice:b);
        Assert.That(first.Position(0,3,4),Is.EqualTo(second.Position(16,3,4)));
    }
}
