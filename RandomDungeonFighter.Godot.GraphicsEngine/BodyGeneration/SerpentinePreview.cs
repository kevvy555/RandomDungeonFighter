using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Owner-bounded rest geometry and uploaded immutable mesh cache.
/// Each actor owns its native skeleton and pose; no animation-time mesh rebuild.</summary>
public sealed class SerpentinePreviewResources
{
    internal sealed record Entry(SerpentineGeometry Geometry,IReadOnlyDictionary<int,ArrayMesh> Meshes);
    private readonly CreatureGenerationCache<Entry> _cache=new(e=>e.Geometry.Geometry.Sections.Sum(s=>(long)s.Mesh.Vertices.Count));
    internal CreatureSurfaceMaterialAdapter Materials {get;}=new();
    public CreatureCacheMetrics Metrics=>_cache.Metrics;
    internal Entry Get(SerpentineParameters p)=>_cache.GetOrCreate(SerpentineGenerationKey.For(p),()=>
    {
        var rest=SerpentineModel.Generate(p);
        var geometry=SerpentineSurface.Bake(rest);
        return new(geometry,geometry.Geometry.Sections.ToDictionary(s=>s.Index,s=>
            NativeCreatureBinding.Upload(s,s.Name=="SerpentineBody"?null:
                new BakedSurfaceSection(rest.Geometry.Section(s.Index).Mesh.Vertices,
                    Array.AsReadOnly(new float[s.Mesh.Vertices.Count])))));
    });
}

public sealed class SerpentinePreview
{
    private readonly CreatureNativePreview _preview;
    private readonly SerpentinePreviewResources _resources;
    private SerpentineMotion _motion;
    private float _seconds,_jaw,_tongue,_hood=1;
    public Node3D Root=>_preview.Root;
    public SerpentineGeometry? Geometry {get;private set;}
    public NativeCreatureBinding? Binding=>_preview.Binding;

    public SerpentinePreview(Material skin,SerpentinePreviewResources? resources=null)
    {
        _preview=new("SerpentinePreview",skin);
        _resources=resources??new();
    }

    public string Configure(SerpentineParameters p)
    {
        ArgumentNullException.ThrowIfNull(p);p.Validate();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var result=_resources.Get(p);var g=result.Geometry with {Parameters=p};
        if(Geometry is null||!ReferenceEquals(Geometry.Geometry,g.Geometry))
            _preview.Rebuild(g.Geometry,false,enableHair:false,sharedMeshes:result.Meshes);
        Geometry=g;
        ApplyMaterials(p);
        Pose(_motion,_seconds,_jaw,_tongue,_hood);
        var m=_resources.Metrics;
        return $"{p.SpineBones} spinal bones | {g.Geometry.TriangleCount:N0} triangles | {g.Geometry.Sections.Sum(s=>s.Mesh.Vertices.Count):N0} vertices\n"+
            $"Preparation/upload {timer.Elapsed.TotalMilliseconds:F2} ms | cache {m.Hits}/{m.Misses} hits/misses";
    }

    private void ApplyMaterials(SerpentineParameters p)
    {
        if(Binding is null||Geometry is null)return;
        var skin=new StandardMaterial3D{AlbedoColor=CreatureSurfaceMaterialAdapter.C(p.Skin.Primary),Roughness=p.Skin.Roughness};
        var eye=new StandardMaterial3D{AlbedoColor=new Color(.85f,.62f,.16f),Roughness=.24f};
        var dark=new StandardMaterial3D{AlbedoColor=new Color(.018f,.02f,.025f),Roughness=.3f};
        var tooth=new StandardMaterial3D{AlbedoColor=new Color(.9f,.85f,.68f),Roughness=.45f};
        var tongue=new StandardMaterial3D{AlbedoColor=new Color(.55f,.12f,.16f),Roughness=.4f};
        var body=_resources.Materials.SnakeBody(p);
        var seed=p.Identity.Seed(CreatureSeedStream.Material);
        var faceStyle=SurfaceMaterialStyle.Preset(CreatureSurfaceMaterial.Reptilian) with
        {Colour=p.Skin.Primary,Roughness=p.Skin.Roughness,DetailFrequency=Math.Clamp(1.5f/p.Skin.ScaleSize,.01f,100),ReliefStrength=p.Skin.ScaleDepth};
        foreach(var section in Geometry.Geometry.Sections)
        {
            var name=section.Name;
            var selected=name=="SerpentineBody"?body:
                name is "Head" or "Jaw" or "Hood_L" or "Hood_R" or "Crest" or "Fins"?
                    (p.Skin.ScaleShape==SerpentineScaleShape.Smooth?skin:_resources.Materials.Get(faceStyle,seed,skin)):
                name.StartsWith("Eye_",StringComparison.Ordinal)?eye:
                name.StartsWith("Pupil_",StringComparison.Ordinal)||name.StartsWith("Nostril_",StringComparison.Ordinal)?dark:
                name is "Teeth" or "Fangs" or "Horns" or "Spikes" or "Rattle"?tooth:
                name.StartsWith("Tongue",StringComparison.Ordinal)?tongue:skin;
            if(p.MaterialOverrides is { } overrides && (name=="SerpentineBody"||name is "Head" or "Jaw" or "Hood_L" or "Hood_R" or "Crest" or "Fins"))
                selected=_resources.Materials.Get(overrides.For(name),overrides.Seed,skin,name=="SerpentineBody"?2:3,p.Length,p.Width);
            Binding.Instances[section.Index].MaterialOverride=selected;
        }
    }

    public void Pose(SerpentineMotion motion,float seconds,float jaw=0,float tongue=0,float hood=1)
    {
        _motion=motion;_seconds=seconds;_jaw=jaw;_tongue=tongue;_hood=hood;
        if(Geometry is not null)
            _preview.Pose(SerpentinePoses.Rotations(Geometry,motion,seconds,jaw,tongue,hood),false);
    }

    public void Inspect(bool skeleton,bool wire)=>_preview.Inspect(skeleton,wire);
}
