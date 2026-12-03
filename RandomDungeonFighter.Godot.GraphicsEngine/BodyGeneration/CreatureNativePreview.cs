using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using Q=System.Numerics.Quaternion;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Shared indexed creature scene composition: one skin binding,
/// surface materials, one body-hair layer and common inspection overlays.
/// Body-plan adapters supply geometry and rotations, not separate renderers.</summary>
public sealed class CreatureNativePreview
{
    public Node3D Root {get;}
    public CreatureGeometry? Geometry {get;private set;}
    public NativeCreatureBinding? Binding {get;private set;}
    public BodyHairPreviewLayer Hair {get;}
    private readonly Material _skin;
    private readonly CreatureSurfaceMaterialAdapter _materials;
    private readonly StandardMaterial3D _eye=new(){AlbedoColor=new Color(.025f,.035f,.045f),Roughness=.18f};
    private readonly MeshInstance3D _skeleton=new(){Visible=false},_wire=new(){Visible=false};
    private IReadOnlyDictionary<int,Q> _rotations=new Dictionary<int,Q>();
    private bool _showSkeleton,_showWire;

    public CreatureNativePreview(string name,Material skin,HairMeshAdapter? hairAdapter=null,CreatureSurfaceMaterialAdapter? materials=null)
    {
        Root=new Node3D{Name=name};_skin=skin??throw new ArgumentNullException(nameof(skin));
        _materials=materials??new CreatureSurfaceMaterialAdapter();
        Hair=new BodyHairPreviewLayer(Root,hairAdapter);
        _skeleton.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.85f,.65f,.22f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,NoDepthTest=true};
        _wire.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.12f,.24f,.32f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        Root.AddChild(_skeleton);Root.AddChild(_wire);
    }

    public void Rebuild(CreatureGeometry geometry,bool spider,PreparedCreatureSurface? surface=null,
        BodyHairSurface? sharedReference=null,bool enableHair=true,IReadOnlyDictionary<int,ArrayMesh>? sharedMeshes=null)
    {
        var next=NativeCreatureBinding.Create(geometry.Skeleton,geometry.Sections,_skin,surface,_materials,sharedMeshes);
        try
        {
            foreach(var s in geometry.Sections)
                if(s.Name.StartsWith("Eye_",StringComparison.Ordinal))next.Instances[s.Index].MaterialOverride=_eye;
            if(enableHair&&(Geometry is null||!SameTopology(Geometry,geometry)))
                Hair.SetReference(sharedReference??new BodyHairSurface(geometry,spider));
        }
        catch{next.Skeleton.Free();throw;}
        if(Binding is not null){Root.RemoveChild(Binding.Skeleton);Binding.Skeleton.Free();}
        Geometry=geometry;Binding=next;Root.AddChild(next.Skeleton);
        _rotations=new Dictionary<int,Q>();RefreshInspection();
    }

    public void Pose(IReadOnlyDictionary<int,Q> rotations,bool updateHair=true)
    {
        if(Geometry is null||Binding is null)return;
        Binding.SetRotations(rotations);_rotations=rotations;
        if(updateHair)Hair.Refresh(Geometry,rotations);
        RefreshInspection();
    }

    public string ConfigureHair(BodyHairSettings settings,HairDetail detail,bool moving)
    {
        Hair.Configure(settings,detail,moving);
        return Geometry is null?"No creature geometry":Hair.Refresh(Geometry,_rotations);
    }

    public void Inspect(bool skeleton,bool wire)
    {
        _showSkeleton=skeleton;_showWire=wire;RefreshInspection();
    }

    private void RefreshInspection()
    {
        _skeleton.Visible=_showSkeleton;_wire.Visible=_showWire;
        if(Geometry is null||!(_showSkeleton||_showWire)){_skeleton.Mesh=null;_wire.Mesh=null;return;}
        var skin=Geometry.Skeleton.SkinMatrices(_rotations);
        _skeleton.Mesh=_showSkeleton?CreatureInspectionMeshes.Skeleton(Geometry.Skeleton,skin):null;
        _wire.Mesh=_showWire?CreatureInspectionMeshes.Wire(Geometry.Sections,skin):null;
    }

    private static bool SameTopology(CreatureGeometry a,CreatureGeometry b)
        =>a.Sections.Count==b.Sections.Count&&a.Sections.Zip(b.Sections).All(p=>
            p.First.Index==p.Second.Index&&p.First.Name==p.Second.Name&&
            p.First.Mesh.Vertices.Count==p.Second.Mesh.Vertices.Count&&p.First.Mesh.Indices.SequenceEqual(p.Second.Mesh.Indices));
}
