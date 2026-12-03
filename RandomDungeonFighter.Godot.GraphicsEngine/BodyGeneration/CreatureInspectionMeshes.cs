using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;
using M=System.Numerics.Matrix4x4;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

internal static class CreatureInspectionMeshes
{
    internal static ArrayMesh Skeleton(IndexedBodySkeleton skeleton,IReadOnlyList<M> skin)
    {
        var lines=new List<Vector3>();
        foreach(var bone in skeleton.Bones)
        {
            if(bone.Parent is not { } p)continue;
            lines.Add(V(N.Transform(skeleton.Bones[p].Pivot,skin[p])));
            lines.Add(V(N.Transform(bone.Pivot,skin[bone.Index])));
        }
        return Lines(lines);
    }

    internal static ArrayMesh Wire(IEnumerable<IndexedBodySection> sections,IReadOnlyList<M> skin)
    {
        var lines=new List<Vector3>();
        foreach(var section in sections)
        {
            var points=section.Mesh.Vertices.Select((p,i)=>V(section.Weights[i].Position(p,skin))).ToArray();
            var edges=new HashSet<(int,int)>();
            for(var i=0;i<section.Mesh.Indices.Count;i+=3)
            {
                var a=section.Mesh.Indices[i];var b=section.Mesh.Indices[i+1];var c=section.Mesh.Indices[i+2];
                edges.Add((Math.Min(a,b),Math.Max(a,b)));edges.Add((Math.Min(b,c),Math.Max(b,c)));
                edges.Add((Math.Min(c,a),Math.Max(c,a)));
            }
            foreach(var (a,b) in edges){lines.Add(points[a]);lines.Add(points[b]);}
        }
        return Lines(lines);
    }

    private static ArrayMesh Lines(IEnumerable<Vector3> vertices)
    {
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);
        return mesh;
    }
    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);
}
