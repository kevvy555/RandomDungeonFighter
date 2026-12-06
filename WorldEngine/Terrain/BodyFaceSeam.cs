using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public readonly record struct BodyChunkFace(int Axis,bool Positive)
{
    public double Coordinate=>Positive?BodyVolumeChunk.Metres:0;
    public Vector3D Normal=>Axis switch{0=>new(Positive?1:-1,0,0),1=>new(0,Positive?1:-1,0),2=>new(0,0,Positive?1:-1),_=>throw new ArgumentOutOfRangeException()};
    public Vector3D Project(Vector3D p)=>Axis switch{0=>new(p.Y,p.Z,0),1=>new(p.X,p.Z,0),2=>new(p.X,p.Y,0),_=>throw new ArgumentOutOfRangeException()};
    public Vector3D Point(Vector3D uv)=>Axis switch{0=>new(Coordinate,uv.X,uv.Y),1=>new(uv.X,Coordinate,uv.Y),2=>new(uv.X,uv.Y,Coordinate),_=>throw new ArgumentOutOfRangeException()};
    public double Distance(Vector3D p)=>Axis switch{0=>p.X-Coordinate,1=>p.Y-Coordinate,2=>p.Z-Coordinate,_=>throw new ArgumentOutOfRangeException()};
    public BodyVolumeChunk Neighbour(BodyVolumeChunk key)=>Axis switch
    {
        0=>key.Offset(Positive?1:-1,0,0),1=>key.Offset(0,Positive?1:-1,0),2=>key.Offset(0,0,Positive?1:-1),
        _=>throw new ArgumentOutOfRangeException()
    };
    public static IReadOnlyList<BodyChunkFace> All {get;}=Array.AsReadOnly(new BodyChunkFace[]{new(0,false),new(0,true),new(1,false),new(1,true),new(2,false),new(2,true)});
}

public sealed record FaceSolidContour(IReadOnlyList<BoundaryEdge> Edges,Vector3D ReferenceUv,bool ReferenceSolid);

/// <summary>Exact planar transition between two triangulated solid/air contours on an exposed
/// body-chunk face. A planar arrangement of contour lines partitions the square; only cells
/// with differing solid classification are triangulated. Unlike a height zipper, contours may
/// end on different sides, turn back or contain closed loops. Internal volume faces have no cap.
/// Coordinates are chunk-local metres; the caller supplies known solid reference samples.</summary>
public static class BodyFaceSeam
{
    public const double Tolerance=.002;
    private const double Epsilon=1e-8;
    private const int ArrangementBudget=8192;

    public static DensityMesh Build(BodyChunkFace face,FaceSolidContour outside,FaceSolidContour inside,long revision)
    {
        var outer=Normalize(outside.Edges);var inner=Normalize(inside.Edges);
        Validate(outer,outside.ReferenceUv);Validate(inner,inside.ReferenceUv);
        double size=BodyVolumeChunk.Metres;
        var polygons=new List<List<Vector3D>>{new(){new(0,0,0),new(size,0,0),new(size,size,0),new(0,size,0)}};
        var lines=new HashSet<(long X,long Y,long C)>();
        foreach(var e in outer.Concat(inner))
        {
            var d=e.B-e.A;var n=new Vector3D(-d.Y,d.X,0).Normalize();
            if(n.X<0||Math.Abs(n.X)<Epsilon&&n.Y<0)n=n*-1;
            var c=Vector3D.Dot(n,e.A);
            var key=((long)Math.Round(n.X*1e7),(long)Math.Round(n.Y*1e7),(long)Math.Round(c*1e6));
            if(!lines.Add(key))continue;
            var next=new List<List<Vector3D>>();
            foreach(var polygon in polygons)
            {
                if(!polygon.Any(p=>Vector3D.Dot(n,p)-c>Epsilon)||!polygon.Any(p=>Vector3D.Dot(n,p)-c<-Epsilon))
                {next.Add(polygon);continue;}
                var a=Clip(polygon,n,c,1);var b=Clip(polygon,n,c,-1);
                if(a.Count>=3)next.Add(a);if(b.Count>=3)next.Add(b);
            }
            if(next.Count>ArrangementBudget)throw new InvalidOperationException("Transition face arrangement exceeds the per-face work budget.");
            polygons=next;
        }
        var vertices=new List<Vector3D>();var normals=new List<Vector3D>();var indices=new List<int>();
        foreach(var polygon in polygons)
        {
            var centre=polygon.Aggregate(default(Vector3D),(a,b)=>a+b)/polygon.Count;
            bool a=Classify(outer,outside.ReferenceUv,outside.ReferenceSolid,centre);
            bool b=Classify(inner,inside.ReferenceUv,inside.ReferenceSolid,centre);
            if(a==b)continue;
            var normal=face.Normal*(b?1:-1);
            var p0=face.Point(polygon[0]);
            for(int i=1;i+1<polygon.Count;i++)
            {
                var p1=face.Point(polygon[i]);var p2=face.Point(polygon[i+1]);
                var cross=Vector3D.Cross(p1-p0,p2-p0);
                if(cross.LengthSquared()<1e-16)continue;
                if(Vector3D.Dot(cross,normal)<0)(p1,p2)=(p2,p1);
                int first=vertices.Count;
                vertices.AddRange([p0,p1,p2]);normals.AddRange([normal,normal,normal]);indices.AddRange([first,first+1,first+2]);
            }
        }
        return new(vertices.ToArray(),normals.ToArray(),indices.ToArray(),revision);
    }

    private static BoundaryEdge[] Normalize(IReadOnlyList<BoundaryEdge> source)
    {
        var points=new List<Vector3D>();var edges=new HashSet<(int,int)>();var result=new List<BoundaryEdge>();
        int Index(Vector3D p)
        {
            p=new(Math.Clamp(p.X,0,BodyVolumeChunk.Metres),Math.Clamp(p.Y,0,BodyVolumeChunk.Metres),0);
            for(int i=0;i<points.Count;i++)if((points[i]-p).LengthSquared()<=Tolerance*Tolerance)return i;
            points.Add(p);return points.Count-1;
        }
        foreach(var edge in source)
        {
            int a=Index(edge.A),b=Index(edge.B);
            if(a==b||!edges.Add(a<b?(a,b):(b,a)))continue;
            result.Add(new(points[a],points[b]));
        }
        return result.ToArray();
    }

    private static void Validate(BoundaryEdge[] edges,Vector3D reference)
    {
        bool OnBorder(Vector3D p)=>p.X<=Tolerance||p.Y<=Tolerance||
            p.X>=BodyVolumeChunk.Metres-Tolerance||p.Y>=BodyVolumeChunk.Metres-Tolerance;
        var endpoints=edges.SelectMany(e=>new[]{e.A,e.B}).ToArray();
        foreach(var p in endpoints)
        {
            if(OnBorder(p))continue;
            if(endpoints.Count(q=>(q-p).LengthSquared()<=Tolerance*Tolerance)%2!=0)
                throw new InvalidOperationException("Open interior transition contour.");
        }
        foreach(var e in edges)
        {
            var d=e.B-e.A;
            var t=Math.Clamp(Vector3D.Dot(reference-e.A,d)/d.LengthSquared(),0,1);
            if((reference-(e.A+d*t)).LengthSquared()<Tolerance*Tolerance)
                throw new InvalidOperationException("Transition reference lies on contour.");
        }
    }

    private static bool Classify(BoundaryEdge[] edges,Vector3D reference,bool solid,Vector3D point)
    {
        var ray=point-reference;
        if(ray.LengthSquared()<Epsilon)return solid;
        foreach(var e in edges)
        {
            var a=e.A-reference;var b=e.B-reference;
            double ca=ray.X*a.Y-ray.Y*a.X,cb=ray.X*b.Y-ray.Y*b.X;
            if((ca>0)==(cb>0))continue;
            var crossing=a+(b-a)*(ca/(ca-cb));
            var t=Vector3D.Dot(crossing,ray)/ray.LengthSquared();
            if(t>0&&t<1)solid=!solid;
        }
        return solid;
    }

    private static List<Vector3D> Clip(List<Vector3D> polygon,Vector3D normal,double c,int sign)
    {
        var result=new List<Vector3D>();
        var a=polygon[^1];var da=(Vector3D.Dot(normal,a)-c)*sign;
        foreach(var b in polygon)
        {
            var db=(Vector3D.Dot(normal,b)-c)*sign;
            if((da>=0)!=(db>=0))result.Add(a+(b-a)*(da/(da-db)));
            if(db>=0)result.Add(b);
            a=b;da=db;
        }
        return result;
    }
}
