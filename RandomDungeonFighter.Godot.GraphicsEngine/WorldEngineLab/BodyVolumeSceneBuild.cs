using WorldEngine.Diagnostics;
using WorldEngine.Geology;
using WorldEngine.Generation;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record BodyVolumeSceneBuild(MetricPosition Centre,double Radius,LabSurfaceBuild Surface,
    IReadOnlyDictionary<BodyVolumeChunk,DensityMesh> Chunks,BodySurfaceJoin Join,long Revision,
    int IndexedChunks,int CacheHits,int CacheMisses,long CacheBytes,double Milliseconds,
    double VolumeMilliseconds,double JoinMilliseconds,int ReusedHeightChunks,int ReusedSeams)
{
    public double GeologyMilliseconds {get;init;}
    public double Spacing {get;init;}=1;
    internal LabSurfaceDensity? OriginalSurfaceDensity {get;init;}
    public IReadOnlyDictionary<DensityMesh,string[]> GeologicalFaces {get;init;}=new Dictionary<DensityMesh,string[]>();
}

public static class BodyVolumeSceneBuilder
{
    public static BodyVolumeSceneBuild Build(WorldLaboratorySession session,LabSurfaceBuild surface,MetricPosition centre,
        TerrainEditSnapshot snapshot,double radius,int budget,CancellationToken token,LabLoadProgress? progress=null,BodyVolumeSceneBuild? previous=null,double spacing=.5)
    {
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var index=new BodyVolumeEditIndex(session.World.Planet.PlanetId,snapshot);
        var selected=BodyVolumeResidency.Select(index,centre,radius,budget);
        long side=MarchingCubes.BodyChunkCells(spacing)+3;
        if(selected.Count*side*side*side>16_000_000)
            throw new InvalidOperationException("Volume sample budget exceeded; increase sparse spacing or reduce resident radius.");
        var chunks=new Dictionary<BodyVolumeChunk,DensityMesh>();
        session.BodyMeshes.SetBaseSource(surface);session.BodyMeshes.BeginBuild();
        var frame=new LocalPlanetFrame(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,surface.Anchor);
        var conforming=ReferenceEquals(previous?.Surface,surface)&&previous?.OriginalSurfaceDensity is { } cachedDensity
            ?cachedDensity:LabSurfaceDensity.Create(surface,frame,session.World.Planet.RadiusMeters,token);
        double BaseDensity(MetricPosition p)=>conforming.Sample(p,session.Density.BaseDensity);
        progress?.Report("Building sparse volume chunks",0,selected.Count);
        foreach(var key in selected)
        {
            token.ThrowIfCancellationRequested();
            chunks.Add(key,session.BodyMeshes.Get(key,index,BaseDensity,token,spacing));
            progress?.Report("Building sparse volume chunks",chunks.Count,selected.Count);
        }
        var volumeMs=watch.Elapsed.TotalMilliseconds;
        var prior=ReferenceEquals(previous?.Surface,surface)?previous?.Join:null;
        progress?.Report("Joining sparse volume and height terrain");
        var join=NativeBodyVolumeSurface.Build(surface,frame,session.World.Planet.RadiusMeters,chunks,index,BaseDensity,token,prior);
        var joinMs=watch.Elapsed.TotalMilliseconds-volumeMs;
        var visual=new GeologyVisualSampler(session.Geology,session.World.Planet.RadiusMeters);
        var faces=new Dictionary<DensityMesh,string[]>();
        progress?.Report("Classifying exposed geology");
        foreach(var pair in chunks)
        {
            var old=previous?.Chunks.GetValueOrDefault(pair.Key);
            if(old is not null&&ReferenceEquals(old.Vertices,pair.Value.Vertices)&&previous!.GeologicalFaces.TryGetValue(old,out var labels))
                faces[pair.Value]=labels;
            else faces[pair.Value]=visual.Faces(pair.Key,pair.Value,token);
            foreach(var seam in join.Seams[pair.Key])
                faces[seam]=previous is not null&&previous.GeologicalFaces.TryGetValue(seam,out var cached)?cached:visual.Faces(pair.Key,seam,token);
        }
        return new BodyVolumeSceneBuild(centre,radius,surface,chunks,join,snapshot.Revision,index.IndexedChunks,
            session.BodyMeshes.Hits,session.BodyMeshes.Misses,session.BodyMeshes.Bytes,watch.Elapsed.TotalMilliseconds,
            volumeMs,joinMs,
            prior is null?0:join.Clips.Where((c,i)=>ReferenceEquals(c,prior.Clips[i])).Count(),
            prior is null?0:join.Seams.Count(p=>prior.Seams.TryGetValue(p.Key,out var old)&&ReferenceEquals(old,p.Value))) {Spacing=spacing,OriginalSurfaceDensity=conforming,GeologicalFaces=faces,GeologyMilliseconds=watch.Elapsed.TotalMilliseconds-volumeMs-joinMs};
    }
}
