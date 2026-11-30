using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonPreviewGeometryTest
{
    [Test]
    public void RunsPreserveAllPhysicalCellsAndDistinctZLevelsWithoutMutatingBody()
    {
        var body=new CelestialBodyState();
        body.SetRoom(-1,0,0);body.SetRoom(0,0,0);body.SetRoom(1,0,0);
        body.SetRoom(3,0,0);body.SetRoom(0,0,1);body.SetStairs(0,0,1);
        body.SetDug(1000,1000,1000);
        var before=body.DugPositions.ToHashSet();
        var planet=new DungeonPreviewData.PlanetPreview("Test",new SphereRegionShape(0,0,0,3),body,new SphereDungeonLayout());
        var runs=DungeonPreviewGeometry.Build(planet,8);
        Assert.That(runs,Does.Contain(new PreviewRun(-1,0,0,3,PreviewCellKind.Room)));
        Assert.That(runs,Does.Contain(new PreviewRun(3,0,0,1,PreviewCellKind.Room)));
        Assert.That(runs,Does.Contain(new PreviewRun(0,0,1,1,PreviewCellKind.Stairs)));
        Assert.That(runs.Sum(r=>r.Length),Is.EqualTo(5));
        Assert.That(body.DugPositions,Is.EquivalentTo(before));
    }

    [Test]
    public void EmptyBodyHasNoInventedPreviewGeometry()
    {
        var planet=new DungeonPreviewData.PlanetPreview("Empty",new SphereRegionShape(0,0,0,1),new CelestialBodyState(),new SphereDungeonLayout());
        Assert.That(DungeonPreviewGeometry.Build(planet,8),Is.Empty);
    }
}
