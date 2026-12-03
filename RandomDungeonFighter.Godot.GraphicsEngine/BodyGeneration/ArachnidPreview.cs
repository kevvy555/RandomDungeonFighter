using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using N=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Species-specific composition using shared native skin binding and
/// body hair. The existing preview owns camera, lights, orbit and viewport.</summary>
public sealed class ArachnidPreview
{
    public Node3D Root {get;}=new(){Name="ArachnidPreview"};
    public ArachnidGeometry? Geometry {get;private set;}
    public NativeCreatureBinding? Binding {get;private set;}
    public BodyHairPreviewLayer Hair {get;}
    private readonly Material _skin;
    private readonly StandardMaterial3D _eye=new(){AlbedoColor=new Color(.025f,.035f,.045f),Roughness=.18f};
    private CreatureTopology? _reference;
    private IReadOnlyDictionary<int,Q> _rotations=new Dictionary<int,Q>();
    private ArachnidMotion _motion;
    private float _seconds;
    private ArachnidJointPose _left,_right;
    private readonly MeshInstance3D _inspection=new(){Visible=false};
    private bool _skeleton,_wire;

    public ArachnidPreview(Material skin,HairMeshAdapter? hairAdapter=null)
    {
        _skin=skin;Hair=new BodyHairPreviewLayer(Root,hairAdapter);
        _inspection.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.85f,.65f,.22f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,NoDepthTest=true};
        Root.AddChild(_inspection);
    }

    public string Configure(ArachnidParameters parameters,BodyHairSurface? sharedReference=null)
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var geometry=ArachnidModel.Generate(parameters);
        var binding=NativeCreatureBinding.Create(geometry.Geometry.Skeleton,geometry.Geometry.Sections,_skin);
        foreach(var s in geometry.Geometry.Sections)
            if(s.Name.StartsWith("Eye_",StringComparison.Ordinal))binding.Instances[s.Index].MaterialOverride=_eye;
        if(_reference!=parameters.Topology)
        {
            Hair.SetReference(sharedReference??new BodyHairSurface(ArachnidModel.Generate(
                ArachnidParameters.Neutral with {Topology=parameters.Topology})));
            _reference=parameters.Topology;
        }
        if(Binding is not null){Root.RemoveChild(Binding.Skeleton);Binding.Skeleton.Free();}
        Binding=binding;Geometry=geometry;Root.AddChild(binding.Skeleton);
        Pose(_motion,_seconds,_left,_right);
        return $"{geometry.Topology.WalkingLegCount} walking legs | {geometry.Topology.EyeCount} eyes | "+
            $"{geometry.Geometry.Skeleton.Bones.Count} bones | {geometry.Geometry.TriangleCount:N0} triangles\n"+
            $"Geometry and native submission {timer.Elapsed.TotalMilliseconds:F2} ms | {Hair.RootCount} hair cards";
    }

    public void Pose(ArachnidMotion motion,float seconds,ArachnidJointPose left=default,ArachnidJointPose right=default,bool updateHair=true)
    {
        _motion=motion;_seconds=seconds;_left=left;_right=right;
        if(Geometry is null||Binding is null)return;
        _rotations=ArachnidPoses.Rotations(Geometry,motion,seconds,left,right);
        Binding.SetRotations(_rotations);
        if(updateHair)Hair.Refresh(Geometry,_rotations);
        RefreshInspection();
    }

    public string ConfigureHair(BodyHairSettings settings,HairDetail detail,bool moving)
    {
        Hair.Configure(settings,detail,moving);
        return Geometry is null?"No arachnid geometry":Hair.Refresh(Geometry,_rotations);
    }

    public void Inspect(bool skeleton,bool wire)
    {
        _skeleton=skeleton;_wire=wire;RefreshInspection();
    }

    private void RefreshInspection()
    {
        _inspection.Visible=_skeleton||_wire;
        if(!_inspection.Visible||Geometry is null){_inspection.Mesh=null;return;}
        var geometry=Geometry.Geometry;var skin=geometry.Skeleton.SkinMatrices(_rotations);
        var lines=new List<Vector3>();
        if(_skeleton)
        foreach(var b in geometry.Skeleton.Bones)
        {
            if(b.Parent is not { } p)continue;
            lines.Add(V(N.Transform(geometry.Skeleton.Bones[p].Pivot,skin[p])));
            lines.Add(V(N.Transform(b.Pivot,skin[b.Index])));
        }
        if(_wire)
        foreach(var s in geometry.Sections)
        {
            var points=s.Mesh.Vertices.Select((p,i)=>V(s.Weights[i].Position(p,skin))).ToArray();
            var edges=new HashSet<(int,int)>();
            for(var i=0;i<s.Mesh.Indices.Count;i+=3)
            {
                var a=s.Mesh.Indices[i];var b=s.Mesh.Indices[i+1];var c=s.Mesh.Indices[i+2];
                edges.Add((Math.Min(a,b),Math.Max(a,b)));edges.Add((Math.Min(b,c),Math.Max(b,c)));edges.Add((Math.Min(c,a),Math.Max(c,a)));
            }
            foreach(var (a,b) in edges){lines.Add(points[a]);lines.Add(points[b]);}
        }
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=lines.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);_inspection.Mesh=mesh;
    }

    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);
}
