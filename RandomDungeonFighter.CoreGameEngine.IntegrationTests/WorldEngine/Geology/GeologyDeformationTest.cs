using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Geology;
using NUnit.Framework;
using WorldEngine.Geology;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologyDeformationTest
{
    [Test]
    public void DeformationIsDeterministicAndPreservesOrderedHorizons()
    {
        var seed=new GeologySeed(1729,"p",1);
        var context=new GeologyContext(2,null,GeologyProvince.FaultZone,null,0,.8,.7,.5,.4);
        var direction=new Vector3D(.1,.3,1).Normalize();
        var a=GeologyDeformation.Evaluate(seed,direction*500000,500000,context);
        var b=GeologyDeformation.Evaluate(seed,direction*500000,500000,context);
        Assert.That(a,Is.EqualTo(b));
        Assert.That(Math.Abs(a.FaultMetres),Is.EqualTo(56).Within(1e-9));
        var column=GeologyColumn.Build(seed,direction,500000,300,SurfaceCoverProfile.Empty,context);
        Assert.That(column.Layers.All(l=>l.TopElevation>l.BottomElevation),Is.True);
        for(int i=1;i<column.Layers.Count;i++)
            Assert.That(column.Layers[i].TopElevation,Is.EqualTo(column.Layers[i-1].BottomElevation));
    }
    [Test]
    public void FaultThrowRequiresRegionalTectonicInfluence()
    {
        var seed=new GeologySeed(1,"p",1);
        var quiet=new GeologyContext(0,null,GeologyProvince.None,null,double.PositiveInfinity,0,0,0,0);
        Assert.That(GeologyDeformation.Evaluate(seed,new(0,0,500000),500000,quiet).FaultMetres,Is.Zero);
    }
}
