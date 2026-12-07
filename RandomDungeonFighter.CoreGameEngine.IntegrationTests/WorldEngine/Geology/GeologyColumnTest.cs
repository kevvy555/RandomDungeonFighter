using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;
using MineIT.WorldGeneration.Terrain.Geology;
using NUnit.Framework;
using WorldEngine.Geology;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologyColumnTest
{
    private static GeologyColumn Build(double originalSurface,SurfaceCoverProfile cover)
    {
        var seed=new GeologySeed(1729,"p",1);
        var context=GeologyContext.Resolve(TectonicPlateLayout.Empty,new(0,0,1),500000,GeologyProvince.SedimentaryBasin);
        return GeologyColumn.Build(seed,new(0,0,1),500000,originalSurface,cover,context);
    }
    [Test]
    public void CoverAndBedrockAreContiguousAndUseOriginalDepth()
    {
        var column=Build(100,new SurfaceCoverProfile([new("soil",2),new("regolith",5)],7));
        Assert.That(column.SampleAtDepth(-1).Kind,Is.EqualTo(GeologicalMaterialKind.Empty));
        Assert.That(column.SampleAtDepth(0).Band,Is.EqualTo(GeologyDepthBand.Surface));
        Assert.That(column.SampleAtDepth(1).Material,Is.EqualTo("soil"));
        Assert.That(column.SampleAtDepth(2).Material,Is.EqualTo("regolith"));
        Assert.That(column.SampleAtDepth(7).Kind,Is.EqualTo(GeologicalMaterialKind.HostRock));
        Assert.That(column.Layers[0].TopElevation,Is.EqualTo(100));
        Assert.That(column.Layers.All(l=>l.ThicknessMetres>0),Is.True);
        for(int i=1;i<column.Layers.Count;i++)
            Assert.That(column.Layers[i].TopElevation,Is.EqualTo(column.Layers[i-1].BottomElevation));
        Assert.That(column.Layers.Last().BottomElevation,Is.EqualTo(-500000));
        Assert.That(column.SampleAtDepth(column.MaximumDepthMetres).Kind,Is.EqualTo(GeologicalMaterialKind.HostRock));
    }
    [Test]
    public void ErosionDoesNotMoveDeeperHorizons()
    {
        var before=Build(200,SurfaceCoverProfile.Empty);
        var after=Build(-100,SurfaceCoverProfile.Empty);
        var common=before.Layers.Where(l=>after.Layers.Any(r=>r.LayerId==l.LayerId)).ToArray();
        Assert.That(common.Length,Is.GreaterThan(1));
        foreach(var layer in common)
            Assert.That(after.Layers.Single(l=>l.LayerId==layer.LayerId).BottomElevation,Is.EqualTo(layer.BottomElevation));
        Assert.That(after.SampleAtDepth(20).ElevationMetres,Is.EqualTo(-120));
    }
    [TestCase(0,GeologyDepthBand.Surface)]
    [TestCase(50,GeologyDepthBand.Shallow)]
    [TestCase(50.001,GeologyDepthBand.Medium)]
    [TestCase(2000,GeologyDepthBand.Medium)]
    [TestCase(2000.001,GeologyDepthBand.Deep)]
    public void GameplayBandsAreNotGeologicalLayerBoundaries(double depth,GeologyDepthBand band)
        =>Assert.That(GeologyColumn.BandAt(depth),Is.EqualTo(band));

    [Test]
    public void CanonicalFaceSeamProducesSameColumn()
    {
        var a=CubeSphereProjection.ToUnitSphere(new(CubeSphereFaceId.PositiveX,-1,0,0));
        var b=CubeSphereProjection.ToUnitSphere(new(CubeSphereFaceId.PositiveZ,1,0,0));
        var seed=new GeologySeed(1729,"p",1);
        var context=GeologyContext.Resolve(TectonicPlateLayout.Empty,a,500000,GeologyProvince.SedimentaryBasin);
        var x=GeologyColumn.Build(seed,a,500000,100,SurfaceCoverProfile.Empty,context);
        var y=GeologyColumn.Build(seed,b,500000,100,SurfaceCoverProfile.Empty,context);
        Assert.That(y.Layers,Is.EqualTo(x.Layers));
        var frame=new LocalPlanetFrame("p",500000,new(CubeSphereFaceId.PositiveZ,1,0,0));
        var point=frame.ToWorld(new(0,-20,0));
        var other=new LocalPlanetFrame("p",500000,new(CubeSphereFaceId.PositiveX,-1,0,0));
        var restored=other.ToWorld(other.ToLocal(point));
        Assert.That(restored.RelativeTo(point).Length(),Is.LessThan(1e-8));
    }
}
