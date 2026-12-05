using MineIT.WorldGeneration.Terrain.Sampling;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
using WorldEngine.Diagnostics;

namespace RandomDungeonFighter.Godot.Tests.WorldEngine;

public sealed class WorldLabGlobeTest
{
    private sealed class RecordingSampler:IPlanetSurfaceSampler
    {
        public List<SurfaceGridSampleRequest> Requests {get;}=[];
        public SurfaceSample Sample(SurfaceSampleRequest request)=>throw new InvalidOperationException("Use row grid.");
        public void SampleGrid(SurfaceGridSampleRequest request,SurfaceSample[] output,SurfaceGridSampleOptions options=default)
        {
            Assert.That(options.SkipFeatureRegionWarm,Is.True);
            Assert.That(request.IncludeInlandHydrology,Is.False);
            Assert.That(request.Height,Is.EqualTo(1));
            Requests.Add(request);
            // Default values suffice for this geometry/warm-up regression.
            Array.Clear(output);
        }
    }

    [Test]
    public void GlobeSamplesSixFacesByRowWithoutWholeFaceWarmup()
    {
        var sampler=new RecordingSampler();var progress=new LabLoadProgress();
        var globe=WorldLabGlobe.Build("test",sampler,4,CancellationToken.None,progress);
        Assert.That(sampler.Requests.Count,Is.EqualTo(24));
        Assert.That(sampler.Requests.Select(x=>x.FaceId).Distinct().Count(),Is.EqualTo(6));
        Assert.That(globe.Vertices.Length,Is.EqualTo(6*4*4*4));
        Assert.That(globe.Indices.Length,Is.EqualTo(6*4*4*6));
        Assert.That(globe.Vertices.All(x=>Math.Abs(x.Length()-WorldLabGlobe.Radius)<.001f),Is.True);
        Assert.That(progress.Current.Percent,Is.EqualTo(100));
        for(int i=0;i<globe.Indices.Length;i+=3)
        {
            var a=globe.Vertices[globe.Indices[i]];
            var b=globe.Vertices[globe.Indices[i+1]];
            var c=globe.Vertices[globe.Indices[i+2]];
            Assert.That((b-a).Cross(c-a).Dot(a),Is.LessThan(0),"Godot clockwise front faces");
        }
    }

    [Test]
    public void CancelledGlobeNeverStartsSampling()
    {
        var sampler=new RecordingSampler();
        Assert.Throws<OperationCanceledException>(()=>WorldLabGlobe.Build("test",sampler,4,new CancellationToken(true)));
        Assert.That(sampler.Requests,Is.Empty);
    }
}
