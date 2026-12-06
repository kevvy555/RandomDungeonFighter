using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class BodyVolumeResidencyTest
{
    [Test]
    public void RemoteEditsRemainRetainedButNotResident()
    {
        var ledger=new TerrainEdits("p");var a=MetricPosition.FromMetres("p",new(8,8,8));
        for(int i=0;i<100;i++)ledger.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,a.Translate(new(i*1024,0,0)),new(2,2,2)));
        var index=new BodyVolumeEditIndex("p",ledger.Snapshot());
        var near=BodyVolumeResidency.Select(index,a,64,64);
        var far=BodyVolumeResidency.Select(index,a.Translate(new(101376,0,0)),64,64);
        Assert.That(ledger.Count,Is.EqualTo(100));
        Assert.That(near.Count,Is.EqualTo(1));
        Assert.That(far.Count,Is.EqualTo(1));
        Assert.That(near.Intersect(far),Is.Empty);
    }
}
