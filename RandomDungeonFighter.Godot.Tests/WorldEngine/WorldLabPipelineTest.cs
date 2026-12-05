using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Sampling;
using RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;
using WorldEngine.Diagnostics;

namespace RandomDungeonFighter.Godot.Tests.WorldEngine;

/// <summary>Uses the shipped source content, not a synthetic flat plane.
/// An isolated 500 km radius keeps the automated smoke case bounded.</summary>
[NonParallelizable]
public sealed class WorldLabPipelineTest
{
    private WorldLaboratorySession _session=null!;

    [OneTimeSetUp]
    public void CreateSession()
    {
        var root=Path.Combine(AppContext.BaseDirectory,"WorldEngine","GenerationContent");
        _session=WorldLaboratorySession.Create(1729,root,500_000,true);
    }

    [Test]
    public void ImportedHeightStageAgreesWithCompleteSurfaceSampler()
    {
        var planet=_session.World.Planet;
        Assert.That(_session.Substances.Catalog.Categories.Count,Is.GreaterThan(0));
        Assert.That(_session.Surface,Is.TypeOf<ProceduralSurfaceProvider>());
        var sampler=(ProceduralSurfaceProvider)_session.Surface;
        foreach(var address in new CubeSphereSurfaceAddress[]{
            new(CubeSphereFaceId.PositiveZ,0,0,0),new(CubeSphereFaceId.PositiveZ,.1,.2,0),
            new(CubeSphereFaceId.NegativeX,.3,-.2,0)})
        {
            var request=new SurfaceSampleRequest(planet.PlanetId,address,false,false);
            var sample=sampler.Sample(request);
            Assert.That(sampler.SampleHeight(request),Is.EqualTo(sample.HeightMeters).Within(1e-9));
            var surface=PlanetCoordinates.FromSurface(planet.PlanetId,planet.RadiusMeters,address with {ElevationMeters=sample.HeightMeters});
            Assert.That(_session.Density.BaseDensity(surface),Is.EqualTo(0).Within(.01));
        }
    }

    [Test]
    public void SurfaceVolumeAndExcavationRebuildUseSameWorldAndRevision()
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        var token=deadline.Token;var progress=new LabLoadProgress();
        var edits=new TerrainEdits(_session.World.Planet.PlanetId);
        var surface=WorldLabBuilds.Surface(_session,new(CubeSphereFaceId.PositiveZ,0,0,0),8,false,token,progress:progress);
        Assert.That(surface.Chunks.Count,Is.GreaterThan(0));
        Assert.That(surface.Diagnostics.MaxHeight,Is.GreaterThanOrEqualTo(surface.Diagnostics.MinHeight));
        Assert.That(surface.Chunks.All(c=>c.Mesh.Indices.Length>0),Is.True);
        var original=WorldLabBuilds.Volume(_session,surface.Anchor,8,1,null,edits.Snapshot(),token,surface,progress);
        Assert.That(original.Patch.Volume.Indices.Length+original.Patch.HeightShell.Indices.Length,Is.GreaterThan(0));
        var grid=original.Grid;
        var brush=new Excavation(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,grid.Frame.ToWorld(new(0,-1,0)),new(1.5,1.5,1.5));
        Assert.That(grid.ContainsEdit(brush),Is.True);
        edits.Commit(brush);
        var removed=WorldLabBuilds.Volume(_session,surface.Anchor,8,1,grid,edits.Snapshot(),token,surface,progress);
        Assert.That(removed.Patch.Volume.Revision,Is.EqualTo(1));
        Assert.That(removed.Grid,Is.SameAs(grid));
        Assert.That(grid.Evaluate(edits.Snapshot()),Is.Not.EqualTo(grid.Evaluate(new TerrainEdits(_session.World.Planet.PlanetId).Snapshot())));
        edits.Commit(brush with {Id=Guid.NewGuid(),Kind=EditKind.Add});
        var added=WorldLabBuilds.Volume(_session,surface.Anchor,8,1,grid,edits.Snapshot(),token,surface,progress);
        Assert.That(added.Patch.Volume.Revision,Is.EqualTo(2));
        Assert.That(edits.Snapshot().Apply(brush.Centre,0),Is.LessThan(0));
    }
}
