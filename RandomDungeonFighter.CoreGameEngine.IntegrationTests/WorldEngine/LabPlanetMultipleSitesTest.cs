using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.SolarSystem;
using NUnit.Framework;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class LabPlanetMultipleSitesTest
{
    [Test]
    public void DistantSitesRetainTheirOwnOrderedSubsetOfTheSameLedger()
    {
        var header=new PlanetHeaderRecord("p","p",1,1,1,.01,"Habitable","Rocky","RockyPlanet",500,24,0,0,0);
        var ledger=new LabPlanetLedger([header],header);var edits=ledger.EditsFor("p");
        var a=new CubeSphereSurfaceAddress(CubeSphereFaceId.PositiveZ,0,0,0);
        var b=new CubeSphereSurfaceAddress(CubeSphereFaceId.NegativeX,.5,.5,0);
        var e1=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,PlanetCoordinates.FromSurface("p",500_000,a),new(2,2,2));
        var e2=e1 with {Id=Guid.NewGuid(),Centre=PlanetCoordinates.FromSurface("p",500_000,b)};
        edits.Commit(e1);edits.Commit(e2);
        ledger.Remember("p",new(a,32,1,null,[e1.Id]));
        ledger.Remember("p",new(b,32,1,null,[e2.Id]));
        Assert.That(ledger.EditedSites("p").Count,Is.EqualTo(2));
        Assert.That(ledger.NearestEditedSite("p",a)!.Select(edits.Snapshot()).Operations.Single().Id,Is.EqualTo(e1.Id));
        Assert.That(ledger.NearestEditedSite("p",b)!.Select(edits.Snapshot()).Operations.Single().Id,Is.EqualTo(e2.Id));
        Assert.That(edits.Count,Is.EqualTo(2));
    }
}
