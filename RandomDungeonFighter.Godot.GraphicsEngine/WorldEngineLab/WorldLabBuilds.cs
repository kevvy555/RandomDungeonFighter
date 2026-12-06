using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.Godot.GraphicsEngine.Rendering.Water;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Sampling;
using MineIT.WorldGeneration.Terrain.Deposits;
using WorldEngine.Generation;
using WorldEngine.Diagnostics;
using WorldEngine.Spatial;
using WorldEngine.Terrain;
using MineIT.SubstanceSystem.Model;
using System.Diagnostics;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record LabSurfaceChunk(SurfaceChunkData Data,CubeSphereSurfaceAddress Centre,
    SurfaceChunkMeshFactory.TerrainGeometry Mesh,SurfaceWaterMeshPlan Water,DecorationChunkResult Decoration);

public sealed record LabSurfaceBuild(CubeSphereSurfaceAddress Anchor,IReadOnlyList<LabSurfaceChunk> Chunks,double Milliseconds,
    int Resolution,bool Decorations,int WindowRadius,int ReusedChunks,LabSurfaceDiagnostics Diagnostics);
public sealed record LabVolumeBuild(DensityGrid Grid,HybridDensityPatch Patch,double Milliseconds,string Geology,
    NativeHybridBuild? Native,string? SeamFailure,int ResidentTiles,long TileBytes,ExcavationExtent Extent,int MeshHits=0,int MeshMisses=0,long MeshCacheBytes=0,IReadOnlyList<Guid>? LocalEditIds=null);

/// <summary>CPU-only jobs, with the source sampler used serially within each job.</summary>
public static class WorldLabBuilds
{
    public static LabSurfaceBuild Surface(WorldLaboratorySession session,CubeSphereSurfaceAddress address,
        int resolution,bool decorations,CancellationToken token,int windowRadius=1,LabSurfaceBuild? previous=null,LabLoadProgress? progress=null)
    {
        if(windowRadius<1||windowRadius>3)throw new ArgumentOutOfRangeException(nameof(windowRadius));
        var watch=Stopwatch.StartNew();
        var planet=session.World.Planet;
        var sample=session.Surface.Sample(new SurfaceSampleRequest(planet.PlanetId,address));
        var anchor=address with {ElevationMeters=sample.HeightMeters};
        var addressing=new CubeSphereChunkAddressing(planet.RadiusMeters,1000);
        var chunks=new List<LabSurfaceChunk>();
        var reusable=previous is not null&&previous.Resolution==resolution&&previous.Decorations==decorations
            ?previous.Chunks.ToDictionary(c=>c.Data.Coordinate):new();
        int reused=0;
        var window=addressing.EnumerateWindow(anchor,windowRadius);
        progress?.Report("Sampling surface chunks",0,window.Count);
        foreach(var coordinate in window)
        {
            token.ThrowIfCancellationRequested();
            if(reusable.TryGetValue(coordinate,out var existing)){chunks.Add(existing);reused++;progress?.Report("Reusing surface chunks",chunks.Count,window.Count);continue;}
            chunks.Add(BuildSurfaceChunk(session,addressing,coordinate,resolution,decorations,token));
            progress?.Report("Sampling surface chunks",chunks.Count,window.Count);
        }
        return new(anchor,chunks,watch.Elapsed.TotalMilliseconds,resolution,decorations,windowRadius,reused,
            LabSurfaceDiagnostics.From(chunks));
    }

    public static LabSurfaceChunk BuildSurfaceChunk(WorldLaboratorySession session,CubeSphereChunkAddressing addressing,
        CubeSphereChunkCoordinate coordinate,int resolution,bool decorations,CancellationToken token)
    {
        var planet=session.World.Planet;
        var data=new SurfaceChunkDataGenerator().Generate(planet,coordinate,session.Surface,addressing,resolution,false,token);
        var centre=addressing.GetChunkCenterAddress(coordinate);
        var mesh=SurfaceChunkMeshFactory.BuildGeometry(data,centre,planet.RadiusMeters,48,token);
        var water=SurfaceWaterMeshFactory.BuildMeshPlan(data,centre,planet.RadiusMeters);
        var decoration=SurfaceChunkDecorationGenerator.GenerateDecorationsForChunk(planet,coordinate,data,
            addressing,session.Surface,decorations,decorations,token);
        return new(data,centre,mesh,water,decoration);
    }

    public static LabVolumeBuild Volume(WorldLaboratorySession session,CubeSphereSurfaceAddress anchor,
        int cells,double spacing,DensityGrid? cached,TerrainEditSnapshot edits,CancellationToken token,LabSurfaceBuild? surface,LabLoadProgress? progress=null,ExcavationExtent? requestedExtent=null)
    {
        var watch=Stopwatch.StartNew();
        var frame=new LocalPlanetFrame(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,anchor);
        var region=(requestedExtent??ExcavationExtent.Initial(cells,spacing)).Include(frame,edits.Operations);
        var extent=region.Size/2;
        var grid=cached is not null&&cached.Min==region.Min&&cached.Cells==region.Cells&&cached.Spacing==region.Spacing
            ?cached:session.DensityTiles.Sample(frame,region.Min,region.Cells,region.Spacing,
            session.Density.BaseDensity,token,(done,total)=>progress?.Report("Sampling density tiles",done,total),region);
        progress?.Report("Polygonising density mesh");
        var patch=MarchingCubes.BuildHybrid(grid,edits,cancellation:token,cache:session.MeshTiles);
        progress?.Report("Querying original geology");
        var planet=session.World.Planet;
        var sample=session.Surface.Sample(new SurfaceSampleRequest(planet.PlanetId,anchor,false));
        var bodies=QuarryGeologySampler.Query(planet,session.Surface,anchor);
        var deep=OriginalGeologyProbe.Sample(planet,session.Surface,frame.ToWorld(new(0,-5,0)));
        var geology=$"Original surface: {sample.Material} | province: {sample.GeologyProvince} | source shallow bodies: {bodies.Count(b=>b.IsShallow)}"
            +$" | 5 m local probe: depth {deep.OriginalDepthMetres:F2} m, {deep.HostDescription}";
        if(deep.ShallowCategory is { } category&&session.Substances.Catalog.Categories.TryGetValue(new SubstanceCategoryId(category),out var definition))
            geology+=$" | catalogue: {definition.Name} ({definition.DominantArchetype})";
        var rayOrigin=new Vector3D(0,region.Min.Y+region.Size,0);
        var hits=new[]{DensityMeshRaycast.Cast(patch.Volume,rayOrigin,new(0,-1,0),2*extent),
            DensityMeshRaycast.Cast(patch.HeightShell,rayOrigin,new(0,-1,0),2*extent)};
        var hit=hits.Where(h=>h.HasValue).OrderBy(h=>h!.Value.Distance).FirstOrDefault();
        geology+=hit is { } ground?$" | centre ray Y {ground.Position.Y:F2} m, revision {ground.Revision}":" | centre ray: no sampled surface";
        NativeHybridBuild? native=null;string? seamFailure=null;
        if(surface is not null)
        {
            progress?.Report("Joining native surface and volume");
            try { native=NativeHybridSurface.Build(surface,grid,patch,planet.PlanetId,planet.RadiusMeters,token); }
            catch(InvalidOperationException error) { seamFailure=error.Message; }
        }
        return new(grid,patch,watch.Elapsed.TotalMilliseconds,geology,native,seamFailure,
            session.DensityTiles.Count,session.DensityTiles.Bytes,region,session.MeshTiles.Hits,session.MeshTiles.Misses,session.MeshTiles.Bytes,edits.Operations.Select(e=>e.Id).ToArray());
    }
}
