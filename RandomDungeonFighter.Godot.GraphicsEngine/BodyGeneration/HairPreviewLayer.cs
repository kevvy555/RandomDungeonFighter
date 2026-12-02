using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One persistent visual per head; rebuild on parameter changes only.
/// Optional guide animation is intentionally capped and preview-only.</summary>
public sealed class HairPreviewLayer
{
    private readonly HairMeshAdapter _adapter=new();
    private readonly MeshInstance3D _mesh=new(){CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    private HairFollicles? _sampler;
    private MorphMesh? _source;
    private HairCards? _cards;
    private HairSettings _settings=HairSettings.Preset(HairPreset.Hairless);
    private HairDetail _detail=HairDetail.Inspection;
    private bool _moving;
    private float _phase;
    public HairPreviewLayer(Node3D head){head.AddChild(_mesh);_mesh.MaterialOverride=_adapter.Material;}
    public void Configure(HairSettings settings,HairDetail detail,bool moving)
    {_settings=settings;_detail=detail;_moving=moving;}
    public string Refresh(HeadMorphModel model,HeadParameters p,Func<HairRoot,bool>? filter=null)
    {
        if(!ReferenceEquals(_source,model.Source))
        {_source=model.Source;_sampler=new HairFollicles(_source);}
        var roots=_sampler!.Generate(model.Landmarks,_settings,_detail);
        if(filter is not null)roots=roots.Where(filter).ToArray();
        _cards=roots.Length==0?null:new HairCards(model.Basis,model.Blend(p),roots,_settings,_detail);
        var data=_cards?.Build();
        _mesh.Mesh=data is null?null:_adapter.Upload(data);_mesh.Visible=data is not null;
        return $"Hair: {roots.Length} cards | {data?.TriangleCount??0:N0} triangles";
    }
    public void Tick()
    {
        if(!_moving||_cards is null||!_mesh.IsInsideTree()||!_mesh.IsVisibleInTree())return;
        const float dt=1f/30;
        _phase+=dt;
        _cards.Step(dt,new N(MathF.Sin(_phase*2)*2,-2.5f,MathF.Cos(_phase)*.6f));
        _mesh.Mesh=_adapter.Upload(_cards.Build());
    }
}
