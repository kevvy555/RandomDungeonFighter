using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

/// <summary>Signed vertical density of the original triangulated height surface.
/// The input is in a common local tangent frame. Spatial bins bound the search;
/// overlapping projected triangles use the uppermost surface. No edit state lives here.</summary>
public sealed class HeightTriangleDensity
{
    private const double BinMetres=32;
    private readonly Dictionary<(long X,long Z),List<Triangle>> _bins=new();
    private readonly record struct Triangle(Vector3D A,Vector3D B,Vector3D C)
    {
        public double Determinant=>(B.Z-C.Z)*(A.X-C.X)+(C.X-B.X)*(A.Z-C.Z);
        public bool TryHeight(Vector3D p,out double height)
        {
            height=0;var det=Determinant;
            if(Math.Abs(det)<1e-10)return false;
            double a=((B.Z-C.Z)*(p.X-C.X)+(C.X-B.X)*(p.Z-C.Z))/det;
            double b=((C.Z-A.Z)*(p.X-C.X)+(A.X-C.X)*(p.Z-C.Z))/det;
            double c=1-a-b;
            if(a< -1e-8||b< -1e-8||c< -1e-8)return false;
            height=a*A.Y+b*B.Y+c*C.Y;return true;
        }
    }

    private static long Bin(double value)=>(long)Math.Floor(value/BinMetres);

    public void Add(Vector3D a,Vector3D b,Vector3D c)
    {
        var triangle=new Triangle(a,b,c);
        if(Math.Abs(triangle.Determinant)<1e-10)return;
        long minX=Bin(Math.Min(a.X,Math.Min(b.X,c.X))),maxX=Bin(Math.Max(a.X,Math.Max(b.X,c.X)));
        long minZ=Bin(Math.Min(a.Z,Math.Min(b.Z,c.Z))),maxZ=Bin(Math.Max(a.Z,Math.Max(b.Z,c.Z)));
        for(long z=minZ;z<=maxZ;z++)for(long x=minX;x<=maxX;x++)
        {
            if(!_bins.TryGetValue((x,z),out var list))_bins.Add((x,z),list=[]);
            list.Add(triangle);
        }
    }

    public bool TrySample(Vector3D point,out double density)
    {
        density=0;
        if(!_bins.TryGetValue((Bin(point.X),Bin(point.Z)),out var candidates))return false;
        double highest=double.NegativeInfinity;
        foreach(var triangle in candidates)
            if(triangle.TryHeight(point,out double height))highest=Math.Max(highest,height);
        if(!double.IsFinite(highest))return false;
        density=point.Y-highest;
        return true;
    }
}
