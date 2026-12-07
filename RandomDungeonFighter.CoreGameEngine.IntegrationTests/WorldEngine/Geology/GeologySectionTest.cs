using NUnit.Framework;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Geology;
using WorldEngine.Geology;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologySectionTest
{
    private static GeologyColumn Column(MetricPosition p)
    {
        var context=new GeologyContext(0,null,GeologyProvince.SedimentaryBasin,null,double.PositiveInfinity,0,0,0,0);
        return GeologyColumn.Build(new(1729,"p",1),p.ToMetres().Normalize(),500000,100,
            new SurfaceCoverProfile([new("soil",2)],2),context);
    }

    [Test]
    public void SectionIsBoundedAndUsesOriginalDatum()
    {
        var origin=MetricPosition.FromMetres("p",new(0,0,500010));
        int calls=0,completed=0;
        GeologyColumn Read(MetricPosition p){calls++;return Column(p);}
        var section=GeologySection.Build(Read,origin,500000,160,250,CancellationToken.None,(done,_)=>completed=done);
        Assert.That(calls,Is.EqualTo(1+GeologySection.Resolution*GeologySection.Resolution));
        Assert.That(completed,Is.EqualTo(256));
        Assert.That(section.Step,Is.EqualTo(10));
        Assert.That(section.DatumElevation,Is.EqualTo(100));
        Assert.That(section.BottomElevation,Is.EqualTo(-150));
        Assert.That(section.At(8,8).SampleAtDepth(1).Material,Is.EqualTo("soil"));
    }
    [Test]
    public void CancellationDoesNotSampleCancelledSection()
    {
        using var cancellation=new CancellationTokenSource();cancellation.Cancel();
        int calls=0;
        Assert.Throws<OperationCanceledException>(()=>GeologySection.Build(p=>{calls++;return Column(p);},
            MetricPosition.FromMetres("p",new(0,0,500010)),500000,160,250,cancellation.Token));
        Assert.That(calls,Is.Zero);
    }
}
