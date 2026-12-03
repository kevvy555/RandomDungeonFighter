using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Immutable, engine-independent reference geometry. Winding is clockwise
/// viewed from outside (same convention as the Godot renderer).</summary>
public sealed class MorphMesh
{
    public IReadOnlyList<Vector3> Vertices { get; }
    public IReadOnlyList<int> Indices { get; }
    public IReadOnlyList<Vector2> Uvs { get; }
    public int TriangleCount => Indices.Count / 3;

    public MorphMesh(IEnumerable<Vector3> vertices, IEnumerable<int> indices, IEnumerable<Vector2>? uvs = null)
    {
        var v = vertices.ToArray();
        var i = indices.ToArray();
        var uv = uvs?.ToArray() ?? [];
        if(v.Length < 3 || i.Length < 3 || i.Length % 3 != 0 ||
           v.Any(p => !Finite(p)) || i.Any(n => n < 0 || n >= v.Length) ||
           uv.Length != 0 && uv.Length != v.Length)
            throw new ArgumentException("Invalid indexed triangle mesh.");
        Vertices = Array.AsReadOnly(v);
        Indices = Array.AsReadOnly(i);
        Uvs = Array.AsReadOnly(uv);
    }

    public static bool Finite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);

    public Vector3[] Normals(IReadOnlyList<Vector3> positions)
    {
        if(positions.Count != Vertices.Count) throw new ArgumentException("Vertex count changed.");
        var normals = new Vector3[positions.Count];
        for(var i=0;i<Indices.Count;i+=3)
        {
            var a=Indices[i]; var b=Indices[i+1]; var c=Indices[i+2];
            var n=Vector3.Cross(positions[c]-positions[a],positions[b]-positions[a]);
            normals[a]+=n; normals[b]+=n; normals[c]+=n;
        }
        // Weld exact duplicate positions for smooth lighting at UV seams. Geometry
        // and UV indices remain unchanged; this is an intentionally smooth clay preview.
        var welded=new Dictionary<Vector3,Vector3>();
        for(var i=0;i<normals.Length;i++)
            welded[positions[i]]=welded.GetValueOrDefault(positions[i])+normals[i];
        for(var i=0;i<normals.Length;i++)
        {
            var n=welded[positions[i]];
            normals[i]=n.LengthSquared()>1e-28f?Vector3.Normalize(n):Vector3.UnitY;
        }
        return normals;
    }

    public MorphMesh Normalized()
    {
        var min=Vertices.Aggregate(Vector3.Min);
        var max=Vertices.Aggregate(Vector3.Max);
        var height=max.Y-min.Y;
        if(height<=1e-6f || !float.IsFinite(height))throw new ArgumentException("Head has no usable height.");
        var center=(min+max)*.5f;
        return new MorphMesh(Vertices.Select(p=>(p-center)*(2/height)),Indices,Uvs);
    }
}
