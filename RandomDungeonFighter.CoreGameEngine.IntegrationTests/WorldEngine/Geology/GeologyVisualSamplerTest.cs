using NUnit.Framework;
using MineIT.WorldGeneration.Terrain.Geology;
using WorldEngine.Geology;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologyVisualSamplerTest
{
    [Test]
    public void EstimateCountsOnlyNewlyRemovedSolidAndNotAnExistingHole()
    {
        var hit=MetricPosition.FromMetres("p",new(1000,1000,1000));
        var brush=MiningBrush.Create(Guid.NewGuid(),hit,new(0,1,0),10,2);
        var context=new GeologyContext(0,null,GeologyProvince.None,null,double.PositiveInfinity,0,0,0,0);
        GeologicalSample Sample(MetricPosition p)=>new(0,10,GeologyDepthBand.Shallow,
            GeologicalMaterialKind.HostRock,"layer","Granite",context);
        var before=new TerrainEdits("p");
        var first=GeologyVisualSampler.EstimateRemovedVolume(brush,before.Snapshot(),_=>-10,Sample,CancellationToken.None);
        Assert.That(first["Granite"],Is.GreaterThan(0));
        before.Commit(brush);
        var repeat=GeologyVisualSampler.EstimateRemovedVolume(brush,before.Snapshot(),_=>-10,Sample,CancellationToken.None);
        Assert.That(repeat,Is.Empty);
        var air=GeologyVisualSampler.EstimateRemovedVolume(brush,new TerrainEdits("p").Snapshot(),_=>10,Sample,CancellationToken.None);
        Assert.That(air,Is.Empty);
    }
}
