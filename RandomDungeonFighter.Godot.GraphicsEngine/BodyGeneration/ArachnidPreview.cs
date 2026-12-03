using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Arachnid-specific parameters and poses over the shared creature
/// native preview. No duplicate material, binding or inspection renderer.</summary>
public sealed class ArachnidPreview
{
    private readonly CreatureNativePreview _preview;
    public Node3D Root=>_preview.Root;
    public ArachnidGeometry? Geometry {get;private set;}
    public NativeCreatureBinding? Binding=>_preview.Binding;
    public BodyHairPreviewLayer Hair=>_preview.Hair;
    private ArachnidMotion _motion;
    private float _seconds;
    private ArachnidJointPose _left,_right;
    private ArachnidParameters? _parameters;
    private CreatureVisualSettings _visual=CreatureVisualSettings.Default;
    private readonly CreatureGenerationCache<SurfaceResult> _cache=new(g=>g.Geometry.Geometry.Sections.Sum(s=>(long)s.Mesh.Vertices.Count));
    private sealed record SurfaceResult(ArachnidGeometry Geometry,PreparedCreatureSurface? Surface);
    public CreatureCacheMetrics CacheMetrics=>_cache.Metrics;

    public ArachnidPreview(Material skin,HairMeshAdapter? hairAdapter=null,CreatureSurfaceMaterialAdapter? materials=null)
        =>_preview=new("ArachnidPreview",skin,hairAdapter,materials);

    public string ConfigureSurface(CreatureVisualSettings visual)
    {
        ArgumentNullException.ThrowIfNull(visual);_visual=visual;
        return Configure(_parameters??ArachnidParameters.Neutral);
    }

    public string Configure(ArachnidParameters parameters,BodyHairSurface? sharedReference=null)
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var before=GC.GetAllocatedBytesForCurrentThread();
        var result=_cache.GetOrCreate(CreatureGenerationKey.Arachnid(parameters,_visual),()=>Generate(parameters));
        _preview.Rebuild(result.Geometry.Geometry,true,result.Surface,sharedReference);
        Geometry=result.Geometry;_parameters=parameters;
        Pose(_motion,_seconds,_left,_right);
        return $"{parameters.Topology.WalkingLegCount} walking legs | {parameters.Topology.EyeCount} eyes | "+
            $"{Geometry.Geometry.Skeleton.Bones.Count} bones | {Geometry.Geometry.TriangleCount:N0} triangles\n"+
            $"Geometry and native submission {timer.Elapsed.TotalMilliseconds:F2} ms | {Hair.RootCount} hair cards | "+
            $"{(GC.GetAllocatedBytesForCurrentThread()-before)/1048576.0:F2} MiB allocated | cache {_cache.Metrics.Hits}/{_cache.Metrics.Misses} hits/misses";
    }

    private SurfaceResult Generate(ArachnidParameters parameters)
    {
        var geometry=ArachnidModel.Generate(parameters);
        if(_visual.IsDefault)return new(geometry,null);
        var baked=ArachnidSurfaceAnchors.Follow(geometry,CreatureSurfaceBaker.Bake(geometry.Geometry,_visual.Noise));
        var prepared=CreatureSurfaceMaterials.Prepare(baked,_visual);
        return new(geometry with {Geometry=prepared.Geometry},prepared);
    }

    public void Pose(ArachnidMotion motion,float seconds,ArachnidJointPose left=default,ArachnidJointPose right=default,bool updateHair=true)
    {
        _motion=motion;_seconds=seconds;_left=left;_right=right;
        if(Geometry is not null)_preview.Pose(ArachnidPoses.Rotations(Geometry,motion,seconds,left,right),updateHair);
    }

    public string ConfigureHair(BodyHairSettings settings,HairDetail detail,bool moving)=>_preview.ConfigureHair(settings,detail,moving);
    public void Inspect(bool skeleton,bool wire)=>_preview.Inspect(skeleton,wire);
}
