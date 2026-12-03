using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>One ordered cross-section. Radius vectors include magnitude and
/// orientation in the common body rest coordinate space.</summary>
public readonly record struct BodyMeshRing(Vector3 Center, Vector3 Width, Vector3 Depth)
{
    internal Vector3 Point(float angle)=>Center+Width*MathF.Sin(angle)+Depth*MathF.Cos(angle);

    internal void Validate()
    {
        if(!MorphMesh.Finite(Center)||!MorphMesh.Finite(Width)||!MorphMesh.Finite(Depth)||
           Width.LengthSquared()<1e-16f||Depth.LengthSquared()<1e-16f||
           Vector3.Cross(Vector3.Normalize(Width),Vector3.Normalize(Depth)).LengthSquared()<1e-8f)
            throw new ArgumentException("Invalid body mesh cross-section.");
    }
}

/// <summary>Stable boundary indices in angular order. A shared ring passed to
/// both adjacent sections produces identical rest positions without welding
/// away their separate mesh identities.</summary>
public sealed record BodySectionMesh(MorphMesh Mesh, IReadOnlyList<int> Start,
    IReadOnlyList<int> End);

/// <summary>Deterministic indexed loft for neck and limb sections. Open
/// boundaries are intentional where another section supplies the adjoining skin.</summary>
public static class BodySectionLoft
{
    public static BodySectionMesh Build(IReadOnlyList<BodyMeshRing> rings,
        int sectors=32,bool capStart=false,bool capEnd=false)
    {
        ArgumentNullException.ThrowIfNull(rings);
        if(rings.Count<2||rings.Count>512)throw new ArgumentOutOfRangeException(nameof(rings));
        if(sectors<8||sectors>256)throw new ArgumentOutOfRangeException(nameof(sectors));
        foreach(var ring in rings)ring.Validate();
        for(var i=1;i<rings.Count;i++)
        {
            var delta=rings[i].Center-rings[i-1].Center;
            if(delta.LengthSquared()<1e-14f)
                throw new ArgumentException("Adjacent cross-sections must have distinct centres.");
            var direction=Vector3.Normalize(delta);
            var a=Vector3.Dot(Vector3.Normalize(Vector3.Cross(rings[i-1].Width,rings[i-1].Depth)),direction);
            var b=Vector3.Dot(Vector3.Normalize(Vector3.Cross(rings[i].Width,rings[i].Depth)),direction);
            if(MathF.Abs(a)<1e-5f||MathF.Abs(b)<1e-5f||MathF.Sign(a)!=MathF.Sign(b))
                throw new ArgumentException("Cross-sections must consistently face along the loft.");
        }
        var vertices=new List<Vector3>(rings.Count*sectors+2);
        var indices=new List<int>();
        foreach(var ring in rings)
            for(var j=0;j<sectors;j++)vertices.Add(ring.Point(MathF.Tau*j/sectors));
        int Index(int row,int col)=>row*sectors+col%sectors;
        for(var row=0;row<rings.Count-1;row++)
        {
            var centre=(rings[row].Center+rings[row+1].Center)*.5f;
            for(var col=0;col<sectors;col++)
            {
                var a=Index(row,col);var b=Index(row,col+1);
                var c=Index(row+1,col);var d=Index(row+1,col+1);
                Face(a,b,c,(vertices[a]+vertices[b]+vertices[c])/3-centre);
                Face(b,d,c,(vertices[b]+vertices[d]+vertices[c])/3-centre);
            }
        }
        if(capStart)Cap(0,rings[0].Center-rings[1].Center);
        if(capEnd)Cap(rings.Count-1,rings[^1].Center-rings[^2].Center);
        return new BodySectionMesh(new MorphMesh(vertices,indices),
            Array.AsReadOnly(Enumerable.Range(0,sectors).ToArray()),
            Array.AsReadOnly(Enumerable.Range((rings.Count-1)*sectors,sectors).ToArray()));

        void Face(int a,int b,int c,Vector3 outward)
        {
            var ab=vertices[b]-vertices[a];var ac=vertices[c]-vertices[a];
            var cross=Vector3.Cross(ab,ac);
            // Angular degeneracy, not an absolute area cutoff: teeth and
            // tapered tips can be valid at sub-millimetre scales.
            if(!MorphMesh.Finite(cross)||ab.LengthSquared()==0||ac.LengthSquared()==0||
                cross.LengthSquared()<=1e-10f*ab.LengthSquared()*ac.LengthSquared())
                throw new ArgumentException("Degenerate body mesh triangle.");
            if(Vector3.Dot(cross,outward)>0)(b,c)=(c,b);
            indices.AddRange([a,b,c]);
        }

        void Cap(int row,Vector3 outward)
        {
            var center=vertices.Count;vertices.Add(rings[row].Center);
            for(var col=0;col<sectors;col++)Face(center,Index(row,col),Index(row,col+1),outward);
        }
    }
}
