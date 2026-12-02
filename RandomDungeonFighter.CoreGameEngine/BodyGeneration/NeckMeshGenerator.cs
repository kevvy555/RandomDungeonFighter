using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct NeckMorphParameters(float Length,float Thickness,float Muscle)
{
    public static NeckMorphParameters Neutral=>new(.5f,.5f,.5f);
    public void Validate()
    {
        if(new[]{Length,Thickness,Muscle}.Any(v=>!float.IsFinite(v)||v<0||v>1))
            throw new ArgumentOutOfRangeException(nameof(NeckMorphParameters));
    }
}

public sealed record NeckMesh(BodySectionMesh Section,Vector3 Base,Vector3 Top);

/// <summary>Exact torso boundary at base, tapered neck, stable top ring for
/// subsequent head attachment. No assumptions about imported head topology.</summary>
public static class NeckMeshGenerator
{
    public static NeckMesh Create(TorsoMesh torso,NeckMorphParameters p)
    {
        ArgumentNullException.ThrowIfNull(torso);p.Validate();
        var socket=BodyBoundaryLoft.Boundary(torso.Mesh,torso.Neck);
        var origin=BodyBoundaryLoft.Center(socket);
        var length=.095f*(.7f+.6f*p.Length);
        var top=origin+Vector3.UnitY*length;
        var rows=new List<Vector3[]>{socket};
        for(var i=1;i<=16;i++)
        {
            var t=i/16f;
            var target=.043f*(.7f+.6f*p.Thickness);
            var bulge=MathF.Sin(MathF.PI*t)*.009f*p.Muscle;
            var ring=BodyBoundaryLoft.Ellipse(socket,Vector3.Lerp(origin,top,t),
                Vector3.UnitY,Vector3.UnitY,target+bulge,(target+bulge)*.85f);
            var blend=Math.Clamp(t*4,0,1);
            for(var j=0;j<ring.Length;j++)
                ring[j]=Vector3.Lerp(socket[j]+Vector3.UnitY*(length*t),ring[j],blend);
            rows.Add(ring);
        }
        return new NeckMesh(BodyBoundaryLoft.Build(rows),origin,top);
    }
}
