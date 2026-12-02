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

    // Absolute corner shapes and nonnegative bilinear weights. The implicit
    // basis weight is (1-n)*(1-e), avoiding negative basis weight when both
    // independent sliders are at maximum. Position parity is exact (roundoff
    // aside); interpolated native normals can differ from CPU recomputed normals.
    public static ArrayMesh Native(HeadMorphModel model)
    {
        var mesh=new ArrayMesh{BlendShapeMode=Mesh.BlendShapeModeEnum.Normalized};
        mesh.AddBlendShape("Nose");
        mesh.AddBlendShape("Eyes");
        mesh.AddBlendShape("NoseAndEyes");
        var shapes=new global::Godot.Collections.Array<global::Godot.Collections.Array>();
        foreach(var p in new[]{new HeadParameters(.5f,1,0),new HeadParameters(.5f,0,1),new HeadParameters(.5f,1,1)})
            shapes.Add(Arrays(model.Basis,model.Blend(p),true));
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,Arrays(model.Basis,model.Basis.Vertices),shapes);
        return mesh;
    }

    public static float[] NativeWeights(HeadParameters p)
    {
        p.Validate();
        return [p.NoseSize*(1-p.EyeSize),(1-p.NoseSize)*p.EyeSize,p.NoseSize*p.EyeSize];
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
