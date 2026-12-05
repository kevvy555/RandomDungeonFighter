using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public readonly record struct BoundaryEdge(Vector3D A,Vector3D B);

/// <summary>Connects two single-valued contours on each side of a rectangular patch.
/// The original edges remain unchanged; zipper breakpoints subdivide only the strip.
/// Fails explicitly for gaps, multivalued boundaries and unsupported contours.</summary>
public static class SurfaceSeam
{
    public const double Tolerance=0.001;

    public static DensityMesh Build(double minX,double maxX,double minZ,double maxZ,
        IReadOnlyList<BoundaryEdge> height,IReadOnlyList<BoundaryEdge> volume,long revision)
    {
        if(!(maxX-minX>Tolerance&&maxZ-minZ>Tolerance))
            throw new ArgumentException("Invalid patch bounds.");
        var vertices=new List<Vector3D>();
        var normals=new List<Vector3D>();
        var indices=new List<int>();
        foreach(var side in new[]{(true,minX,minZ,maxZ),(true,maxX,minZ,maxZ),
            (false,minZ,minX,maxX),(false,maxZ,minX,maxX)})
        {
            var (isX,fixedValue,lo,hi)=side;
            double Along(Vector3D p)=>isX?p.Z:p.X;
            double Across(Vector3D p)=>isX?p.X:p.Z;
            Vector3D Point(double t,double y)=>isX?new(fixedValue,y,t):new(t,y,fixedValue);
            BoundaryEdge[] Select(IReadOnlyList<BoundaryEdge> source)=>source.Where(e=>
                Math.Abs(Across(e.A)-fixedValue)<=Tolerance&&Math.Abs(Across(e.B)-fixedValue)<=Tolerance&&
                Math.Abs(Along(e.A)-Along(e.B))>1e-8).ToArray();
            var h=Select(height);var v=Select(volume);
            var cuts=h.Concat(v).SelectMany(e=>new[]{Along(e.A),Along(e.B)})
                .Where(t=>t>=lo-Tolerance&&t<=hi+Tolerance).Select(t=>Math.Clamp(t,lo,hi))
                .Append(lo).Append(hi).Distinct().Order().ToArray();
            for(int i=0;i<cuts.Length-1;i++)
            {
                var a=cuts[i];var b=cuts[i+1];
                if(b-a<1e-8)continue;
                var mid=(a+b)*.5;
                var top=Find(h,mid,Along);var bottom=Find(v,mid,Along);
                var h0=Point(a,At(top,a,Along));var h1=Point(b,At(top,b,Along));
                var v0=Point(a,At(bottom,a,Along));var v1=Point(b,At(bottom,b,Along));
                // A crossing between contours needs two separate triangles, not a bow-tie.
                double da=h0.Y-v0.Y,db=h1.Y-v1.Y;
                if(da*db<0)
                {
                    double t=da/(da-db);var cross=h0+(h1-h0)*t;
                    Triangle(h0,cross,v0);Triangle(cross,h1,v1);
                }
                else {Triangle(h0,h1,v1);Triangle(h0,v1,v0);}
            }
        }
        return new(vertices.ToArray(),normals.ToArray(),indices.ToArray(),revision);

        void Triangle(Vector3D a,Vector3D b,Vector3D c)
        {
            var cross=Vector3D.Cross(b-a,c-a);
            if(cross.LengthSquared()<1e-18)return;
            var n=cross.Normalize();int start=vertices.Count;
            vertices.AddRange([a,b,c]);normals.AddRange([n,n,n]);indices.AddRange([start,start+1,start+2]);
        }
    }

    private static BoundaryEdge Find(BoundaryEdge[] edges,double t,Func<Vector3D,double> along)
    {
        var candidates=edges.Where(e=>t>=Math.Min(along(e.A),along(e.B))-1e-8&&
            t<=Math.Max(along(e.A),along(e.B))+1e-8).ToArray();
        if(candidates.Length==0)throw new InvalidOperationException("Patch boundary has a contour gap.");
        var y=At(candidates[0],t,along);
        if(candidates.Any(e=>Math.Abs(At(e,t,along)-y)>Tolerance))
            throw new InvalidOperationException("Patch boundary has multiple surface heights.");
        return candidates[0];
    }

    private static double At(BoundaryEdge edge,double t,Func<Vector3D,double> along)
    {
        var a=along(edge.A);var b=along(edge.B);
        return edge.A.Y+(edge.B.Y-edge.A.Y)*Math.Clamp((t-a)/(b-a),0,1);
    }
}
