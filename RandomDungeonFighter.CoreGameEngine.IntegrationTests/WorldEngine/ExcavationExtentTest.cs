using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class ExcavationExtentTest
{
    [Test]
    public void ExpandsAcrossNegativeBoundaryAndPreservesAnchor()
    {
        var frame=new LocalPlanetFrame("p",1000,new(CubeSphereFaceId.PositiveZ,0,0,0));
        var initial=ExcavationExtent.Initial(32,1);
        var brush=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,frame.ToWorld(new(-17,0,0)),new(3,3,3));
        var extent=initial.Include(frame,[brush]);
        Assert.That(extent.X,Is.EqualTo(-32));Assert.That(extent.Cells,Is.EqualTo(48));
        Assert.That(extent.Spacing,Is.EqualTo(1));
        Assert.That(extent.Include(frame,[brush]),Is.EqualTo(extent));
    }

    [Test]
    public void ProvisionalEditDoesNotChangeLedgerUntilPublished()
    {
        var ledger=new TerrainEdits("p");
        var edit=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,MetricPosition.Origin("p"),new(1,1,1));
        var candidate=ledger.Propose([edit]);
        Assert.That(ledger.Count,Is.Zero);Assert.That(candidate.Revision,Is.EqualTo(1));
        ledger.Publish(candidate,0);Assert.That(ledger.Count,Is.EqualTo(1));
        Assert.Throws<InvalidOperationException>(()=>ledger.Publish(candidate,0));
    }
}
