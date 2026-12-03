using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>UV tangents packed as XYZ + handedness, compatible with the
/// native mesh array. Degenerate UV triangles use an orthogonal fallback.</summary>
public static class MeshTangents
{
    public static float[] Calculate(MorphMesh mesh,IReadOnlyList<Vector3> normals)
    {
        var count=mesh.Vertices.Count;
        if(mesh.Uvs.Count!=count||normals.Count!=count)throw new ArgumentException("UV/normal count mismatch.");
        var tangent=new Vector3[count];var bitangent=new Vector3[count];
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            var x=mesh.Vertices[b]-mesh.Vertices[a];var y=mesh.Vertices[c]-mesh.Vertices[a];
            var u=mesh.Uvs[b]-mesh.Uvs[a];var v=mesh.Uvs[c]-mesh.Uvs[a];
            var det=u.X*v.Y-u.Y*v.X;
            if(MathF.Abs(det)<1e-8f)continue;
            var t=(x*v.Y-y*u.Y)/det;var bt=(y*u.X-x*v.X)/det;
            tangent[a]+=t;tangent[b]+=t;tangent[c]+=t;
            bitangent[a]+=bt;bitangent[b]+=bt;bitangent[c]+=bt;
        }
        var result=new float[count*4];
        for(var i=0;i<count;i++)
        {
            var n=normals[i];var t=tangent[i]-n*Vector3.Dot(n,tangent[i]);
            if(t.LengthSquared()<1e-12f)t=Vector3.Cross(n,MathF.Abs(n.Y)<.9f?Vector3.UnitY:Vector3.UnitX);
            t=Vector3.Normalize(t);
            result[i*4]=t.X;result[i*4+1]=t.Y;result[i*4+2]=t.Z;
            result[i*4+3]=Vector3.Dot(Vector3.Cross(n,t),bitangent[i])<0?-1:1;
        }
        return result;
    }
}
