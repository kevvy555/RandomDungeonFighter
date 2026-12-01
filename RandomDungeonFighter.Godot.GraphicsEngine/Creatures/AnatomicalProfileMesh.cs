using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Tessellates the same unit profile used by physical contact and
/// inspection. Side sectors use the existing directional atlas; caps are separate.</summary>
public static class AnatomicalProfileMesh
{
    private const int SectorSteps=8;
    private static readonly int[] Faces=[0,2,1,3];

    public static ArrayMesh Build(AnatomicalPartShape.Profile profile)
    {
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var indices=new List<int>();
        var rings=profile.Rings;
        Vector3 Orient(Vector3 v)=>profile.AlongDepth?new(v.X,-v.Z,v.Y):v;
        void Add(Vector3 position,Vector3 normal,Vector2 tex)
        {
            vertices.Add(Orient(position));normals.Add(Orient(normal));uv.Add(tex);
        }
        for(var sector=0;sector<4;sector++)
        {
            var first=vertices.Count;
            for(var row=0;row<rings.Count;row++)
            {
                var ring=rings[row];
                var lo=rings[Math.Max(0,row-1)];var hi=rings[Math.Min(rings.Count-1,row+1)];
                var slope=(hi.Radius-lo.Radius)/(hi.Axis-lo.Axis);
                for(var col=0;col<=SectorSteps;col++)
                {
                    var u=col/(float)SectorSteps;
                    var theta=(sector+u-.5f)*MathF.PI/2;
                    var x=MathF.Sin(theta);var z=MathF.Cos(theta);
                    var tex=DirectionalCreatureMesh.Sample(Faces[sector],u,ring.Axis+.5f,false).UV;
                    Add(new(x*ring.Radius,ring.Axis,z*ring.Radius),new Vector3(x,-slope,z).Normalized(),tex);
                }
            }
            for(var row=0;row<rings.Count-1;row++)
            for(var col=0;col<SectorSteps;col++)
            {
                var a=first+row*(SectorSteps+1)+col;var b=a+1;var d=a+SectorSteps+1;var c=d+1;
                indices.AddRange([a,c,b,a,d,c]);
            }
        }
        AddCap(rings[0],false);
        AddCap(rings[^1],true);
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);return mesh;

        void AddCap(AnatomicalPartShape.Ring ring,bool top)
        {
            var start=vertices.Count;var face=top?4:5;var n=top?Vector3.Up:Vector3.Down;
            Add(new(0,ring.Axis,0),n,DirectionalCreatureMesh.Sample(face,.5f,.5f,false).UV);
            for(var i=0;i<=SectorSteps*4;i++)
            {
                var theta=(i/(float)SectorSteps-.5f)*MathF.PI/2;
                var x=MathF.Sin(theta)*ring.Radius;var z=MathF.Cos(theta)*ring.Radius;
                Add(new(x,ring.Axis,z),n,DirectionalCreatureMesh.Sample(face,x+.5f,(top?-z:z)+.5f,false).UV);
                if(i==0)continue;
                if(top)indices.AddRange([start,start+i+1,start+i]);
                else indices.AddRange([start,start+i,start+i+1]);
            }
        }
    }
}
