using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Shared native skin binding, mesh upload and pose submission for
/// variable creature hierarchies. The caller owns the scene lifecycle.</summary>
public sealed class NativeCreatureBinding
{
    public Skeleton3D Skeleton {get;}
    public IReadOnlyDictionary<int,MeshInstance3D> Instances {get;}
    private readonly IndexedBodySkeleton _rest;

    private NativeCreatureBinding(IndexedBodySkeleton rest,Skeleton3D skeleton,Dictionary<int,MeshInstance3D> instances)
    {
        _rest=rest;Skeleton=skeleton;Instances=instances;
    }

    public static NativeCreatureBinding Create(IndexedBodySkeleton rest,IReadOnlyList<IndexedBodySection> sections,
        Material material)
    {
        ArgumentNullException.ThrowIfNull(rest);ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(material);
        if(sections.Count==0)throw new ArgumentException("Creature has no renderable surfaces.");
        var next=new Skeleton3D{Name="BodySkeleton"};
        var instances=new Dictionary<int,MeshInstance3D>();
        try
        {
            var skin=new Skin();
            foreach(var b in rest.Bones)
            {
                var i=next.AddBone(b.Name);
                if(i!=b.Index)throw new InvalidOperationException("Native bone ordering differs.");
                if(b.Parent is { } p)next.SetBoneParent(i,p);
                var local=V(rest.LocalRest(i));
                next.SetBoneRest(i,new Transform3D(Basis.Identity,local));
                next.SetBonePosePosition(i,local);
                next.SetBonePoseRotation(i,Quaternion.Identity);
                next.SetBonePoseScale(i,Vector3.One);
                skin.AddBind(i,new Transform3D(Basis.Identity,-V(b.Pivot)));
            }
            var bounds=ConservativeBounds(rest,sections);
            foreach(var section in sections)
            {
                var mesh=new MeshInstance3D{Name=section.Name,Mesh=Upload(section),
                    MaterialOverride=material,Skin=skin,Skeleton=new NodePath(".."),CustomAabb=bounds};
                next.AddChild(mesh);instances.Add(section.Index,mesh);
            }
            return new(rest,next,instances);
        }
        catch{next.Free();throw;}
    }

    public void SetRotations(IReadOnlyDictionary<int,Q> rotations)
    {
        ArgumentNullException.ThrowIfNull(rotations);
        foreach(var (i,q) in rotations)
            if(i<0||i>=_rest.Bones.Count||!float.IsFinite(q.LengthSquared())||q.LengthSquared()<1e-12f)
                throw new ArgumentException("Invalid pose rotation.",nameof(rotations));
        foreach(var b in _rest.Bones)
        {
            var q=Q.Normalize(rotations.GetValueOrDefault(b.Index,Q.Identity));
            Skeleton.SetBonePoseRotation(b.Index,new Quaternion(q.X,q.Y,q.Z,q.W));
        }
    }

    private static Aabb ConservativeBounds(IndexedBodySkeleton rest,IReadOnlyList<IndexedBodySection> sections)
    {
        var reach=new float[rest.Bones.Count];
        foreach(var b in rest.Bones)
            reach[b.Index]=b.Parent is { } p?reach[p]+N.Distance(b.Pivot,rest.Bones[p].Pivot):b.Pivot.Length();
        var extent=Math.Max(2f,reach.Max());
        foreach(var s in sections)
        for(var i=0;i<s.Mesh.Vertices.Count;i++)
        foreach(var w in s.Weights[i].Influences)
        {
            if(w.BoneIndex<0||w.BoneIndex>=rest.Bones.Count)throw new ArgumentException("Skin bone index is invalid.");
            extent=Math.Max(extent,reach[w.BoneIndex]+N.Distance(s.Mesh.Vertices[i],rest.Bones[w.BoneIndex].Pivot));
        }
        var e=Vector3.One*(extent*1.1f);
        return new Aabb(-e,e*2);
    }

    public static ArrayMesh Upload(IndexedBodySection section)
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
                bones[i*4+j]=influences[j].BoneIndex;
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

    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);
}
