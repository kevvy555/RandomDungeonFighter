using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.SolarSystem;
using NUnit.Framework;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class LabPlanetLedgerTest
{
    private static PlanetHeaderRecord Body(string id)=>new(id,id,1,1,1,.01,"Habitable","Rocky","RockyPlanet",500,24,0,0,0);

    [Test]
    public void PlanetVisitsRetainIndependentEditsAndOriginalRadius()
    {
        var a=Body("a");var b=Body("b");
        var ledger=new LabPlanetLedger([a,b],a with {RadiusKm=300});
        var edits=ledger.EditsFor("a");
        edits.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,MetricPosition.Origin("a"),new(2,2,2)));
        ledger.Remember("a",new(new(CubeSphereFaceId.PositiveZ,0,0,0),32,1,null));
        Assert.That(ledger.EditsFor("b").Count,Is.Zero);
        Assert.That(ledger.EditsFor("a"),Is.SameAs(edits));
        Assert.That(ledger.Site("a")!.Cells,Is.EqualTo(32));
        Assert.That(ledger.Header("a").RadiusKm,Is.EqualTo(300));
        Assert.That(ledger.RetainedEdits,Is.EqualTo(1));
    }
}
