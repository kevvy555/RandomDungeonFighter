using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Six directional atlas patches. Rig-local +Z is the anatomical
/// front, +Y is up. UVs never cross the padded atlas face boundaries.</summary>
public static class DirectionalCreatureMesh
{
    public const int Tile=132;
    private static readonly (Vector3 Normal,Vector3 U,Vector3 V)[] Faces=
    [
        (Vector3.Back,Vector3.Right,Vector3.Up),
        (Vector3.Forward,Vector3.Left,Vector3.Up),
        (Vector3.Right,Vector3.Forward,Vector3.Up),
        (Vector3.Left,Vector3.Back,Vector3.Up),
        (Vector3.Up,Vector3.Right,Vector3.Forward),
        (Vector3.Down,Vector3.Right,Vector3.Back)
    ];

    public static (Vector3 Position,Vector3 Normal,Vector2 UV) Sample(int face,float u,float v,bool spherical)
    {
        if(face<0||face>=Faces.Length)throw new ArgumentOutOfRangeException(nameof(face));
        if(!float.IsFinite(u)||!float.IsFinite(v)||u<0||u>1||v<0||v>1)
            throw new ArgumentOutOfRangeException(nameof(u));
        var (normal,horizontal,vertical)=Faces[face];
        var point=normal*.5f+horizontal*(u-.5f)+vertical*(v-.5f);
        if(spherical)
        {
            normal=point.Normalized();
            point=normal*.5f;
        }
        var uv=new Vector2(((face%3)*Tile+2+u*(Tile-4))/(3*Tile),
            ((face/3)*Tile+2+(1-v)*(Tile-4))/(2*Tile));
        return(point,normal,uv);
    }

    public static ArrayMesh Build(bool spherical)
    {
        var steps=spherical?12:1;
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var indices=new List<int>();
        for(var face=0;face<Faces.Length;face++)
        {
            var start=vertices.Count;
            for(var y=0;y<=steps;y++)
            for(var x=0;x<=steps;x++)
            {
                var sample=Sample(face,x/(float)steps,y/(float)steps,spherical);
                vertices.Add(sample.Position);normals.Add(sample.Normal);uv.Add(sample.UV);
            }
            for(var y=0;y<steps;y++)
            for(var x=0;x<steps;x++)
            {
                var a=start+y*(steps+1)+x;
                var b=a+1;var d=a+steps+1;var c=d+1;
                indices.AddRange([a,c,b,a,d,c]);
            }
        }
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }
}
