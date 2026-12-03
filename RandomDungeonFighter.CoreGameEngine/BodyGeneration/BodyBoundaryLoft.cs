using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Lofts explicit corresponding boundary samples, including nonplanar
/// sockets. Adjacent parts share positions exactly rather than approximate rings.</summary>
public static class BodyBoundaryLoft
{
    public static Vector3 Center(IReadOnlyList<Vector3> loop)
    {
        ArgumentNullException.ThrowIfNull(loop);
        if(loop.Count<3||loop.Any(p=>!MorphMesh.Finite(p)))
            throw new ArgumentException("Invalid boundary loop.");
        return loop.Aggregate(Vector3.Zero,(a,b)=>a+b)/loop.Count;
    }

    public static Vector3[] Boundary(MorphMesh mesh,IReadOnlyList<int> indices)
        =>indices.Select(i=>mesh.Vertices[i]).ToArray();

    public static BodySectionMesh Build(IReadOnlyList<Vector3[]> rows,bool capEnd=false)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if(rows.Count<2||rows.Count>512)throw new ArgumentOutOfRangeException(nameof(rows));
        var n=rows[0].Length;
        if(n<3||n>256||rows.Any(r=>r.Length!=n))throw new ArgumentException("Boundary topology differs.");
        var centers=rows.Select(Center).ToArray();
        var axis=centers[1]-centers[0];
        var normal=Vector3.Zero;
        for(var i=0;i<n;i++)normal+=Vector3.Cross(rows[0][i]-centers[0],rows[0][(i+1)%n]-centers[0]);
        var orientation=Vector3.Dot(normal,axis);
        if(!float.IsFinite(orientation)||MathF.Abs(orientation)<1e-12f)
            throw new ArgumentException("Boundary winding cannot be established.");
        var reverse=orientation<0;
        var vertices=rows.SelectMany(r=>r).ToList();
        var triangles=new List<int>();
        for(var row=0;row<rows.Count-1;row++)
        {
            if(Vector3.DistanceSquared(centers[row],centers[row+1])<1e-12f)
                throw new ArgumentException("Adjacent boundary centers coincide.");
            for(var i=0;i<n;i++)
            {
                var a=row*n+i;var b=row*n+(i+1)%n;
                var c=a+n;var d=b+n;
                Face(a,c,b);Face(b,c,d);
            }
        }
        if(capEnd)
        {
            var center=vertices.Count;vertices.Add(centers[^1]);
            for(var i=0;i<n;i++)Face(center,(rows.Count-1)*n+(i+1)%n,(rows.Count-1)*n+i);
        }
        return new BodySectionMesh(new MorphMesh(vertices,triangles),
            Array.AsReadOnly(Enumerable.Range(0,n).ToArray()),
            Array.AsReadOnly(Enumerable.Range((rows.Count-1)*n,n).ToArray()));

        void Face(int a,int b,int c)
        {
            var normal=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
            if(!MorphMesh.Finite(normal)||normal.LengthSquared()<1e-20f)
                throw new ArgumentException("Degenerate boundary loft triangle.");
            if(reverse)(b,c)=(c,b);
            triangles.AddRange([a,b,c]);
        }
    }

    /// <summary>Translate a socket into a regular ellipse without reordering
    /// vertices; phase comes from the original first sample and winding.</summary>
    public static Vector3[] Ellipse(IReadOnlyList<Vector3> socket,Vector3 center,
        Vector3 originalAxis,Vector3 axis,float radiusA,float radiusB)
    {
        if(radiusA<=0||radiusB<=0||!float.IsFinite(radiusA)||!float.IsFinite(radiusB))
            throw new ArgumentOutOfRangeException(nameof(radiusA));
        var origin=Center(socket);
        originalAxis=Vector3.Normalize(originalAxis);axis=Vector3.Normalize(axis);
        var first=socket[0]-origin;
        var u=Vector3.Normalize(first-originalAxis*Vector3.Dot(first,originalAxis));
        var v=Vector3.Cross(originalAxis,u);
        if(Vector3.Dot(socket[1]-origin,v)<Vector3.Dot(first,v))v=-v;
        var rotation=Rotation(originalAxis,axis);
        u=Vector3.Transform(u,rotation);v=Vector3.Transform(v,rotation);
        return Enumerable.Range(0,socket.Count).Select(i=>
        {
            var angle=MathF.Tau*i/socket.Count;
            return center+u*(radiusA*MathF.Cos(angle))+v*(radiusB*MathF.Sin(angle));
        }).ToArray();
    }

    private static Quaternion Rotation(Vector3 from,Vector3 to)
    {
        var dot=Math.Clamp(Vector3.Dot(from,to),-1,1);
        if(dot>.999999f)return Quaternion.Identity;
        if(dot<-.999999f)
        {
            var axis=Vector3.Cross(from,MathF.Abs(from.Y)<.9f?Vector3.UnitY:Vector3.UnitX);
            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis),MathF.PI);
        }
        return Quaternion.Normalize(new Quaternion(Vector3.Cross(from,to),1+dot));
    }
}
