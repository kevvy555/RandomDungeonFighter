using WorldEngine.Diagnostics;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record BodyVolumeSceneBuild(MetricPosition Centre,double Radius,LabSurfaceBuild Surface,
    IReadOnlyDictionary<BodyVolumeChunk,DensityMesh> Chunks,BodySurfaceJoin Join,long Revision,
    int IndexedChunks,int CacheHits,int CacheMisses,long CacheBytes,double Milliseconds,
    double VolumeMilliseconds,double JoinMilliseconds,int ReusedHeightChunks,int ReusedSeams);

public static class BodyVolumeSceneBuilder
{
    public static BodyVolumeSceneBuild Build(WorldLaboratorySession session,LabSurfaceBuild surface,MetricPosition centre,
        TerrainEditSnapshot snapshot,double radius,int budget,CancellationToken token,LabLoadProgress? progress=null,BodyVolumeSceneBuild? previous=null)
    {
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var index=new BodyVolumeEditIndex(session.World.Planet.PlanetId,snapshot);
        var selected=BodyVolumeResidency.Select(index,centre,radius,budget);
        var chunks=new Dictionary<BodyVolumeChunk,DensityMesh>();session.BodyMeshes.BeginBuild();
        double BaseDensity(MetricPosition p)=>session.BodyMeshes.SampleBase(p,session.Density.BaseDensity);
        progress?.Report("Building sparse volume chunks",0,selected.Count);
        foreach(var key in selected)
        {
            token.ThrowIfCancellationRequested();
            chunks.Add(key,session.BodyMeshes.Get(key,index,BaseDensity,token));
            progress?.Report("Building sparse volume chunks",chunks.Count,selected.Count);
        }
        var volumeMs=watch.Elapsed.TotalMilliseconds;
        var prior=ReferenceEquals(previous?.Surface,surface)?previous?.Join:null;
        var frame=new LocalPlanetFrame(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,surface.Anchor);
        progress?.Report("Joining sparse volume and height terrain");
        var join=NativeBodyVolumeSurface.Build(surface,frame,session.World.Planet.RadiusMeters,chunks,index,BaseDensity,token,prior);
        return new(centre,radius,surface,chunks,join,snapshot.Revision,index.IndexedChunks,
            session.BodyMeshes.Hits,session.BodyMeshes.Misses,session.BodyMeshes.Bytes,watch.Elapsed.TotalMilliseconds,
            volumeMs,watch.Elapsed.TotalMilliseconds-volumeMs,
            prior is null?0:join.Clips.Where((c,i)=>ReferenceEquals(c,prior.Clips[i])).Count(),
            prior is null?0:join.Seams.Count(p=>prior.Seams.TryGetValue(p.Key,out var old)&&ReferenceEquals(old,p.Value)));
    }
}
