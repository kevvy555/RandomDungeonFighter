using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Native skeleton and independently skinned surfaces for the isolated
/// preview. Core owns geometry, rest pivots and weights; this adapter only binds
/// them to Godot and submits pose rotations.</summary>
public sealed class UpperBodyNativeRig
{
    public Node3D Root {get;}=new(){Name="UpperBodyRig"};
    public Skeleton3D Skeleton {get;private set;}=null!;
    public UpperBodyGeometry Geometry {get;private set;}=null!;
    public UpperBodyGeometry CurrentGeometry {get;private set;}=null!;
    public IReadOnlyDictionary<BodySectionId,MeshInstance3D> Instances=>_instances;
    private readonly Dictionary<BodySectionId,MeshInstance3D> _instances=new();
    private readonly Material _material;
    private NativeCreatureBinding? _binding;
    private readonly MeshInstance3D _overlay=new(){Visible=false};
    private readonly MeshInstance3D _wire=new(){Visible=false};
    private bool _showSkeleton,_showWire;
    private UpperBodyPose _pose=UpperBodyPose.Neutral;
    private float _correctedLeft=-1,_correctedRight=-1;
    private LegPoseParameters _correctedLeftLeg,_correctedRightLeg;

    public UpperBodyNativeRig(Material material)
    {
        _material=material??throw new ArgumentNullException(nameof(material));
        _overlay.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.85f,.64f,.22f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,NoDepthTest=true};
        _wire.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.12f,.24f,.32f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        Root.AddChild(_overlay);Root.AddChild(_wire);
    }

    public void Rebuild(UpperBodyGeometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        // Prepare a detached native skeleton and meshes before replacing the
        // previous preview so rejected geometry does not erase it.
        var binding=NativeCreatureBinding.Create(geometry.Skeleton.Indexed,
            geometry.Sections.Select(IndexedBodySection.FromHumanoid).ToArray(),_material);
        if(Skeleton is not null){Root.RemoveChild(Skeleton);Skeleton.Free();}
        _binding=binding;
        Skeleton=binding.Skeleton;Geometry=geometry;CurrentGeometry=geometry;_instances.Clear();
        _correctedLeft=_correctedRight=0;
        _correctedLeftLeg=_correctedRightLeg=default;
        foreach(var pair in binding.Instances)_instances.Add((BodySectionId)pair.Key,pair.Value);
        Root.AddChild(Skeleton);
        SetPose(_pose);
    }

    public void SetPose(UpperBodyPose pose)
    {
        ArgumentNullException.ThrowIfNull(pose);
        if(Skeleton is null){_pose=pose;return;}
        var rotations=pose.Rotations(Geometry.Skeleton);
        if(_correctedLeft!=pose.Left.ElbowBend||_correctedRight!=pose.Right.ElbowBend||
            CorrectiveAnglesChanged(_correctedLeftLeg,pose.LeftLeg)||CorrectiveAnglesChanged(_correctedRightLeg,pose.RightLeg))
        {
            var corrected=UpperBodyCorrectives.Apply(Geometry,pose);
            foreach(var section in corrected.Sections)
            {
                var previous=CurrentGeometry.Section(section.Id);
                if(!ReferenceEquals(previous.Mesh,section.Mesh)||!previous.Normals.SequenceEqual(section.Normals))
                    _instances[section.Id].Mesh=Upload(section);
            }
            CurrentGeometry=corrected;
            _correctedLeft=pose.Left.ElbowBend;_correctedRight=pose.Right.ElbowBend;
            _correctedLeftLeg=pose.LeftLeg;_correctedRightLeg=pose.RightLeg;
        }
        _binding!.SetRotations(rotations.ToDictionary(r=>(int)r.Key,r=>r.Value));
        _pose=pose;
        RefreshOverlays();
    }

    private static bool CorrectiveAnglesChanged(LegPoseParameters a,LegPoseParameters b)
        =>a.KneeFlexion!=b.KneeFlexion||a.AnkleFlexion!=b.AnkleFlexion||a.AnkleRoll!=b.AnkleRoll;

    public void Inspect(bool skeleton,bool wire)
    {
        _showSkeleton=skeleton;_showWire=wire;
        RefreshOverlays();
    }

    private void RefreshOverlays()
    {
        _overlay.Visible=_showSkeleton;_wire.Visible=_showWire;
        if(Skeleton is null)return;
        if(!_showSkeleton&&!_showWire){_overlay.Mesh=null;_wire.Mesh=null;return;}
        var skin=Geometry.Skeleton.SkinMatrices(_pose.Rotations(Geometry.Skeleton));
        if(_showSkeleton)
        {
            var lines=new List<Vector3>();
            foreach(var bone in Geometry.Skeleton.Bones)
            {
                if(bone.Parent is not { } p)continue;
                var parent=Geometry.Skeleton.Bones[(int)p];
                lines.Add(V(N.Transform(parent.Pivot,skin[(int)p])));
                lines.Add(V(N.Transform(bone.Pivot,skin[(int)bone.Id])));
            }
            _overlay.Mesh=Lines(lines);
        }
        else _overlay.Mesh=null;
        if(_showWire)
        {
            var lines=new List<Vector3>();
            foreach(var section in CurrentGeometry.Sections)
            {
                var points=section.Mesh.Vertices.Select((p,i)=>section.Weights[i].Position(p,skin)).ToArray();
                var edges=new HashSet<(int,int)>();
                for(var i=0;i<section.Mesh.Indices.Count;i+=3)
                {
                    var a=section.Mesh.Indices[i];var b=section.Mesh.Indices[i+1];var c=section.Mesh.Indices[i+2];
                    edges.Add((Math.Min(a,b),Math.Max(a,b)));edges.Add((Math.Min(b,c),Math.Max(b,c)));
                    edges.Add((Math.Min(c,a),Math.Max(c,a)));
                }
                foreach(var (a,b) in edges){lines.Add(V(points[a]));lines.Add(V(points[b]));}
            }
            _wire.Mesh=Lines(lines);
        }
        else _wire.Mesh=null;
    }

    public static ArrayMesh Upload(SkinnedBodySection section)
        =>NativeCreatureBinding.Upload(IndexedBodySection.FromHumanoid(section));

    private static ArrayMesh Lines(IEnumerable<Vector3> vertices)
    {
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);
        return mesh;
    }

    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);
}
