using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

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
        var next=new Skeleton3D{Name="BodySkeleton"};
        var instances=new Dictionary<BodySectionId,MeshInstance3D>();
        try
        {
            var skin=new Skin();
            foreach(var b in geometry.Skeleton.Bones)
            {
                var i=next.AddBone(b.Id.ToString());
                if(i!=(int)b.Id)throw new InvalidOperationException("Native bone ordering differs.");
                if(b.Parent is { } parent)next.SetBoneParent(i,(int)parent);
                var local=V(geometry.Skeleton.LocalRest(b.Id));
                next.SetBoneRest(i,new Transform3D(Basis.Identity,local));
                next.SetBonePosePosition(i,local);
                next.SetBonePoseRotation(i,Quaternion.Identity);
                next.SetBonePoseScale(i,Vector3.One);
                skin.AddBind(i,new Transform3D(Basis.Identity,-V(b.Pivot)));
            }
            foreach(var section in geometry.Sections)
            {
                var mesh=new MeshInstance3D{Name=section.Id.ToString(),Mesh=Upload(section),
                    MaterialOverride=_material,Skin=skin,Skeleton=new NodePath(".."),
                    CustomAabb=new Aabb(new Vector3(-2,-2,-2),new Vector3(4,4,4))};
                next.AddChild(mesh);instances.Add(section.Id,mesh);
            }
        }
        catch{next.Free();throw;}
        if(Skeleton is not null){Root.RemoveChild(Skeleton);Skeleton.Free();}
        Skeleton=next;Geometry=geometry;CurrentGeometry=geometry;_instances.Clear();
        _correctedLeft=_correctedRight=0;
        _correctedLeftLeg=_correctedRightLeg=default;
        foreach(var pair in instances)_instances.Add(pair.Key,pair.Value);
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
        foreach(var b in Geometry.Skeleton.Bones)
            Skeleton.SetBonePoseRotation((int)b.Id,G(rotations.GetValueOrDefault(b.Id,Q.Identity)));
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
    {
        var count=section.Mesh.Vertices.Count;
        if(section.Normals.Count!=count||section.Weights.Count!=count)
            throw new ArgumentException("Skin arrays do not match mesh.");
        var bones=new int[count*4];var weights=new float[count*4];
        for(var i=0;i<count;i++)
        {
            var influences=section.Weights[i].Influences;
            for(var j=0;j<influences.Count;j++)
            {
                bones[i*4+j]=(int)influences[j].Bone;
                weights[i*4+j]=influences[j].Weight;
            }
        }
        var arrays=new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=section.Mesh.Vertices.Select(V).ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=section.Normals.Select(V).ToArray();
        arrays[(int)Mesh.ArrayType.Index]=section.Mesh.Indices.ToArray();
        arrays[(int)Mesh.ArrayType.Bones]=bones;
        arrays[(int)Mesh.ArrayType.Weights]=weights;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }

    private static ArrayMesh Lines(IEnumerable<Vector3> vertices)
    {
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);
        return mesh;
    }

    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);
    private static Quaternion G(Q q)=>new(q.X,q.Y,q.Z,q.W);
}
