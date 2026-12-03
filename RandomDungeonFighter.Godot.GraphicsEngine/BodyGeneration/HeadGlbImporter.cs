using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;
using N2=System.Numerics.Vector2;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Import a static head for clay inspection, not a general character importer.
/// Extract the largest static mesh by vertex count, combine its triangle surfaces,
/// retain UVs where complete, and normalize its height. Explicitly rejects skinned meshes.</summary>
public static class HeadGlbImporter
{
    public static (MorphMesh Mesh,string Description) Load(string path,int yawDegrees)
    {
        if(!string.Equals(Path.GetExtension(path),".glb",StringComparison.OrdinalIgnoreCase)||!System.IO.File.Exists(path))
            throw new ArgumentException("Select an existing GLB file.");
        if(new FileInfo(path).Length>100*1024*1024)throw new ArgumentException("POC GLB limit is 100 MB.");
        if(yawDegrees is not (0 or 90 or 180 or 270))throw new ArgumentOutOfRangeException(nameof(yawDegrees));
        var document=new GltfDocument();var state=new GltfState();
        var error=document.AppendFromFile(path,state);
        if(error!=Error.Ok)throw new InvalidDataException($"GLB import failed: {error}.");
        var root=document.GenerateScene(state)??throw new InvalidDataException("GLB did not generate a scene.");
        try
        {
            var candidates=new List<(MeshInstance3D Node,Transform3D Transform,int Count)>();
            Collect(root,Transform3D.Identity,candidates);
            if(candidates.Count==0)throw new InvalidDataException("No static triangle mesh found in GLB.");
            var chosen=candidates.OrderByDescending(x=>x.Count).First();
            var mesh=(ArrayMesh)chosen.Node.Mesh!;
            if(chosen.Count>150000)throw new InvalidDataException("Head exceeds the POC limit of 150,000 vertices.");
            var vertices=new List<N>();var indices=new List<int>();var uvs=new List<N2>();var allUv=true;
            var transform=new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(yawDegrees)),Vector3.Zero)*chosen.Transform;
            var mirrored=transform.Basis.Determinant()<0;
            for(var s=0;s<mesh.GetSurfaceCount();s++)
            {
                if(mesh.SurfaceGetPrimitiveType(s)!=Mesh.PrimitiveType.Triangles)
                    throw new InvalidDataException("Head contains a non-triangle surface.");
                var a=mesh.SurfaceGetArrays(s);
                var points=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var offset=vertices.Count;
                vertices.AddRange(points.Select(p=>transform*p).Select(p=>new N(p.X,p.Y,p.Z)));
                var ix=a[(int)Mesh.ArrayType.Index].VariantType==Variant.Type.Nil?Array.Empty<int>():a[(int)Mesh.ArrayType.Index].AsInt32Array();
                if(ix.Length==0)ix=Enumerable.Range(0,points.Length).ToArray();
                if(ix.Length%3!=0||ix.Any(i=>i<0||i>=points.Length))throw new InvalidDataException("Invalid GLB triangle indices.");
                for(var i=0;i<ix.Length;i+=3)
                {
                    indices.Add(offset+ix[i]);indices.Add(offset+ix[i+(mirrored?2:1)]);indices.Add(offset+ix[i+(mirrored?1:2)]);
                }
                var uv=a[(int)Mesh.ArrayType.TexUV].VariantType==Variant.Type.Nil?Array.Empty<Vector2>():a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                allUv&=uv.Length==points.Length;
                uvs.AddRange(uv.Select(p=>new N2(p.X,p.Y)));
            }
            var head=new MorphMesh(vertices,indices,allUv?uvs:null).Normalized();
            return (head,$"{Path.GetFileName(path)} | {chosen.Node.Name} | {head.TriangleCount:N0} triangles | clay preview");
        }
        finally{root.Free();}
    }

    private static void Collect(Node node,Transform3D parent,List<(MeshInstance3D,Transform3D,int)> results)
    {
        var transform=node is Node3D n?parent*n.Transform:parent;
        if(node is MeshInstance3D instance&&instance.Mesh is ArrayMesh mesh&&instance.Skin is null)
        {
            var count=Enumerable.Range(0,mesh.GetSurfaceCount()).Sum(s=>mesh.SurfaceGetArrayLen(s));
            if(count>0)results.Add((instance,transform,count));
        }
        foreach(var child in node.GetChildren())Collect(child,transform,results);
    }
}
