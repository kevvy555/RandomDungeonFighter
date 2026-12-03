using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Cross-section radii in metres, sampled along an ordered rest-space path.</summary>
public readonly record struct SplineCrossSection(Vector3 Center,float WidthRadius,float HeightRadius);

public sealed record SplineAnatomyMesh(MorphMesh Mesh,IReadOnlyList<float> Longitudinal,
    IReadOnlyList<BodyMeshRing> Rings);

/// <summary>Reusable transported-frame loft. Path samples need not be straight.
/// Exact UV seam duplicates retain the same position and longitudinal coordinate.</summary>
public static class SplineAnatomy
{
    public static SplineAnatomyMesh Build(IReadOnlyList<SplineCrossSection> path,int sectors,
        bool capStart=true,bool capEnd=true)
    {
        ArgumentNullException.ThrowIfNull(path);
        if(path.Count is <2 or >512)throw new ArgumentOutOfRangeException(nameof(path));
        if(sectors is <8 or >256)throw new ArgumentOutOfRangeException(nameof(sectors));
        var distance=new float[path.Count];
        for(var i=0;i<path.Count;i++)
        {
            var p=path[i];
            if(!MorphMesh.Finite(p.Center)||!float.IsFinite(p.WidthRadius)||!float.IsFinite(p.HeightRadius)||
                p.WidthRadius<.0001f||p.HeightRadius<.0001f)
                throw new ArgumentException("Invalid spline cross-section.",nameof(path));
            if(i==0)continue;
            var d=Vector3.Distance(p.Center,path[i-1].Center);
            if(!float.IsFinite(d)||d<.0001f)throw new ArgumentException("Coincident spline samples.",nameof(path));
            distance[i]=distance[i-1]+d;
        }
        if(!float.IsFinite(distance[^1]))throw new ArgumentException("Spline length is not finite.",nameof(path));
        var rings=Frames(path);
        var loft=BodySectionLoft.Build(rings,sectors,capStart,capEnd);
        var positions=loft.Mesh.Vertices.ToList();
        var indices=loft.Mesh.Indices.ToArray();
        var uv=new List<Vector2>(positions.Count+path.Count);
        var longitudinal=new List<float>(positions.Count+path.Count);
        for(var i=0;i<path.Count;i++)
        for(var j=0;j<sectors;j++)
        {
            var t=distance[i]/distance[^1];
            uv.Add(new((float)j/sectors,t));longitudinal.Add(t);
        }
        if(capStart){uv.Add(new(.5f,0));longitudinal.Add(0);}
        if(capEnd){uv.Add(new(.5f,1));longitudinal.Add(1);}
        var sideCount=path.Count*sectors;
        var duplicates=new int[path.Count];
        for(var i=0;i<path.Count;i++)
        {
            duplicates[i]=positions.Count;positions.Add(positions[i*sectors]);
            uv.Add(new(1,distance[i]/distance[^1]));longitudinal.Add(distance[i]/distance[^1]);
        }
        for(var i=0;i<indices.Length;i+=3)
        {
            var a=indices[i];var b=indices[i+1];var c=indices[i+2];
            if(a>=sideCount||b>=sideCount||c>=sideCount)continue;
            if(a%sectors!=sectors-1&&b%sectors!=sectors-1&&c%sectors!=sectors-1)continue;
            for(var j=i;j<i+3;j++)
                if(indices[j]%sectors==0)indices[j]=duplicates[indices[j]/sectors];
        }
        return new(new MorphMesh(positions,indices,uv),longitudinal.AsReadOnly(),Array.AsReadOnly(rings));
    }

    private static BodyMeshRing[] Frames(IReadOnlyList<SplineCrossSection> path)
    {
        var rings=new BodyMeshRing[path.Count];
        var previous=Vector3.Zero;var width=Vector3.Zero;
        for(var i=0;i<path.Count;i++)
        {
            var tangent=path[Math.Min(i+1,path.Count-1)].Center-path[Math.Max(i-1,0)].Center;
            if(tangent.LengthSquared()<1e-8f)throw new ArgumentException("Spline reverses at a sample.");
            tangent=Vector3.Normalize(tangent);
            if(i==0)
            {
                var axis=MathF.Abs(Vector3.Dot(tangent,Vector3.UnitY))<.95f?Vector3.UnitY:Vector3.UnitX;
                width=Vector3.Normalize(Vector3.Cross(axis,tangent));
            }
            else
            {
                var dot=Math.Clamp(Vector3.Dot(previous,tangent),-1,1);
                if(dot<-.9999f)throw new ArgumentException("Spline contains an unsupported reversal.");
                var cross=Vector3.Cross(previous,tangent);
                if(cross.LengthSquared()>1e-12f)
                    width=Vector3.Transform(width,Quaternion.CreateFromAxisAngle(Vector3.Normalize(cross),MathF.Acos(dot)));
                width=Vector3.Normalize(width-tangent*Vector3.Dot(width,tangent));
            }
            var height=Vector3.Normalize(Vector3.Cross(tangent,width));
            rings[i]=new(path[i].Center,width*path[i].WidthRadius,height*path[i].HeightRadius);
            previous=tangent;
        }
        return rings;
    }
}
