using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Native mesh upload only. Geometry computation stays in the reusable Core POC.</summary>
public static class HeadMeshAdapter
{
    private static Vector3 V(N p)=>new(p.X,p.Y,p.Z);

    private static global::Godot.Collections.Array Arrays(MorphMesh mesh,IReadOnlyList<N> positions,bool shape=false)
    {
        var arrays=new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=positions.Select(V).ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=mesh.Normals(positions).Select(V).ToArray();
        if(!shape)
        {
            arrays[(int)Mesh.ArrayType.Index]=mesh.Indices.ToArray();
            if(mesh.Uvs.Count!=0)arrays[(int)Mesh.ArrayType.TexUV]=mesh.Uvs.Select(p=>new Vector2(p.X,p.Y)).ToArray();
        }
        return arrays;
    }

    public static ArrayMesh Direct(HeadMorphModel model,HeadParameters parameters)
    {
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,Arrays(model.Basis,model.Direct(parameters)));
        return mesh;
    }

    public static ArrayMesh Attached(AttachedHeadMesh fit)
    {
        var arrays=Arrays(fit.Mesh,fit.Mesh.Vertices);
        arrays[(int)Mesh.ArrayType.Normal]=fit.Normals.Select(V).ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }

    // Godot normalized absolute targets add (target - basis) * weight.
    // One target per parameter avoids exponential corner combinations.
    // Vertex parity is exact; native interpolated normals can differ.
    public static ArrayMesh Native(HeadMorphModel model)
    {
        var mesh=new ArrayMesh{BlendShapeMode=Mesh.BlendShapeMode.Normalized};
        foreach(var target in model.Targets)mesh.AddBlendShape(target.Name);
        var shapes=new global::Godot.Collections.Array<global::Godot.Collections.Array>();
        foreach(var target in model.Targets)
            shapes.Add(Arrays(model.Basis,MorphTarget.Blend(model.Basis,[(target,1f)]),true));
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,Arrays(model.Basis,model.Basis.Vertices),shapes);
        return mesh;
    }

    public static float[] NativeWeights(HeadParameters p)
    {
        p.Validate();
        return [p.NoseSize,p.EyeSize,p.MouthSize,p.EarSize,p.ChinSize];
    }

    public static void ApplyNative(MeshInstance3D instance,HeadParameters p)
    {
        var weights=NativeWeights(p);
        for(var i=0;i<weights.Length;i++)instance.SetBlendShapeValue(i,weights[i]);
    }

    public static ArrayMesh Wire(MorphMesh mesh,IReadOnlyList<N> positions)
    {
        var edges=new HashSet<(int,int)>();
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})edges.Add((Math.Min(x,y),Math.Max(x,y)));
        }
        var arrays=new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=edges.SelectMany(e=>new[]{V(positions[e.Item1]),V(positions[e.Item2])}).ToArray();
        var result=new ArrayMesh();result.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);
        return result;
    }
}
