using Godot;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Projects decorative placement records onto the actual rendered height
/// triangles. A small XZ spatial index avoids scanning the complete mesh per rock.</summary>
public sealed class LabSurfaceProjection
{
    private const float BinMetres=32;
    private readonly Dictionary<(int X,int Z),List<Triangle>> _bins=new();
    private readonly record struct Triangle(Vector3 A,Vector3 B,Vector3 C);

    public LabSurfaceProjection(SurfaceChunkMeshFactory.TerrainGeometry geometry,Transform3D transform)
    {
        var vertices=geometry.Vertices.Select(v=>transform*v.Position).ToArray();
        for(int i=0;i<geometry.Indices.Length;i+=3)
        {
            var t=new Triangle(vertices[geometry.Indices[i]],vertices[geometry.Indices[i+1]],vertices[geometry.Indices[i+2]]);
            int minX=Bin(Math.Min(t.A.X,Math.Min(t.B.X,t.C.X))),maxX=Bin(Math.Max(t.A.X,Math.Max(t.B.X,t.C.X)));
            int minZ=Bin(Math.Min(t.A.Z,Math.Min(t.B.Z,t.C.Z))),maxZ=Bin(Math.Max(t.A.Z,Math.Max(t.B.Z,t.C.Z)));
            for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
            {
                if(!_bins.TryGetValue((x,z),out var list))_bins.Add((x,z),list=[]);
                list.Add(t);
            }
        }
    }

    private static int Bin(float coordinate)=>(int)MathF.Floor(coordinate/BinMetres);

    public Vector3? Project(Vector3 point)
    {
        if(!_bins.TryGetValue((Bin(point.X),Bin(point.Z)),out var candidates))return null;
        float? height=null;
        foreach(var t in candidates)
        {
            var ab=t.B-t.A;var ac=t.C-t.A;var p=point-t.A;
            float denominator=ab.X*ac.Z-ab.Z*ac.X;
            if(MathF.Abs(denominator)<1e-6f)continue;
            float u=(p.X*ac.Z-p.Z*ac.X)/denominator;
            float v=(ab.X*p.Z-ab.Z*p.X)/denominator;
            if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
            float y=t.A.Y+ab.Y*u+ac.Y*v;
            if(height is null||y>height.Value)height=y;
        }
        return height is float value?new Vector3(point.X,value,point.Z):null;
    }
}
