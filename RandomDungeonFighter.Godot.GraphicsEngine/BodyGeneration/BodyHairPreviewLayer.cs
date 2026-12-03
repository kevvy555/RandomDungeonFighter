using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One persistent body hair mesh. Pose/morph edits re-evaluate roots
/// on skinned geometry; optional guide motion is capped across all regions.</summary>
public sealed class BodyHairPreviewLayer
{
    private readonly HairMeshAdapter _adapter;
    private readonly MeshInstance3D _mesh=new(){Name="BodyHair",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    private BodyHairSurface? _surface;
    private HairRoot[] _roots=[];
    private IReadOnlyList<HairCards> _cards=[];
    private BodyHairSettings _settings=BodyHairSettings.Preset(false);
    private HairDetail _detail=HairDetail.Inspection;
    private bool _moving;
    private float _phase;

    public BodyHairPreviewLayer(Node3D parent,HairMeshAdapter? adapter=null)
    {
        _adapter=adapter??new HairMeshAdapter();
        parent.AddChild(_mesh);_mesh.MaterialOverride=_adapter.Material;
    }

    public bool Visible {get=>_mesh.Visible;set=>_mesh.Visible=value;}
    public void SetMoving(bool moving)=>_moving=moving;
    public int RootCount=>_roots.Length;
    public int TriangleCount=>_roots.Length*HairSettings.Budget(_detail).Segments*2;

    public void SetReference(UpperBodyGeometry reference)=>SetReference(new BodyHairSurface(reference));
    public void SetReference(ArachnidGeometry reference)=>SetReference(new BodyHairSurface(reference));

    public void SetReference(BodyHairSurface surface)
    {
        _surface=surface??throw new ArgumentNullException(nameof(surface));
        _roots=_surface.Roots(_settings,_detail);
    }

    public void Configure(BodyHairSettings settings,HairDetail detail,bool moving)
    {
        _settings=settings;_detail=detail;_moving=moving;
        _roots=_surface?.Roots(settings,detail)??[];
    }

    public string Refresh(UpperBodyGeometry? geometry,UpperBodyPose pose)
    {
        _cards=geometry is null||_surface is null||_roots.Length==0?[]:
            _surface.Cards(geometry,pose,_roots,_settings,_detail);
        Upload();
        return $"Body hair: {RootCount} cards | {TriangleCount:N0} triangles";
    }

    public string Refresh(ArachnidGeometry geometry,IReadOnlyDictionary<int,System.Numerics.Quaternion> rotations)
    {
        _cards=_surface is null||_roots.Length==0?[]:_surface.Cards(geometry,rotations,_roots,_settings,_detail);
        Upload();
        return $"Body hair: {RootCount} cards | {TriangleCount:N0} triangles";
    }

    public string Refresh(CreatureGeometry geometry,IReadOnlyDictionary<int,System.Numerics.Quaternion> rotations)
    {
        _cards=_surface is null||_roots.Length==0?[]:_surface.Cards(geometry,rotations,_roots,_settings,_detail);
        Upload();
        return $"Body hair: {RootCount} cards | {TriangleCount:N0} triangles";
    }

    public void Tick()
    {
        if(!_moving||_cards.Count==0||!_mesh.IsInsideTree()||!_mesh.IsVisibleInTree())return;
        const float dt=1f/30;_phase+=dt;
        var remaining=20;
        foreach(var group in _cards)
        {
            if(remaining<=0)break;
            var count=Math.Min(remaining,group.Guides.Count);
            group.Step(dt,new N(MathF.Sin(_phase*2)*.16f,-.22f,MathF.Cos(_phase)*.05f),count);
            remaining-=count;
        }
        Upload();
    }

    private void Upload()
    {
        _mesh.Mesh=_cards.Count==0?null:_adapter.Upload(BodyHairSurface.Combine(_cards));
    }
}
