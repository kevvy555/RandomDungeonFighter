using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Terminal hoof module with the same ankle interface as the
/// ordinary foot. Plantigrade and raised-hock stance remain independent.</summary>
internal static class AlternativeFootMesh
{
    internal static FootMesh CreateHoof(LegMesh leg,FootMorphParameters p,HumanoidStance stance)
    {
        var socket=BodyBoundaryLoft.Boundary(leg.Lower.Mesh,leg.Lower.End);
        var center=leg.Ankle;var height=.085f*LowerBodyMorphRange.Scale(p.Height,.3f);
        var width=.055f*LowerBodyMorphRange.Scale(p.Width,.3f);
        var depth=.075f*LowerBodyMorphRange.Scale(p.Length,.3f);
        var drop=stance==HumanoidStance.Digitigrade?.17f:0;
        var rows=new List<Vector3[]>{socket};
        for(var i=1;i<=14;i++)
        {
            var t=i/14f;
            var blend=Math.Clamp(t*4,0,1);
            var c=center+new Vector3(0,-(height+drop)*t,depth*.4f*t);
            var ring=BodyBoundaryLoft.Ellipse(socket,c,-Vector3.UnitY,-Vector3.UnitY,
                width*(.65f+.35f*t),depth*(.65f+.35f*t));
            for(var j=0;j<ring.Length;j++)ring[j]=Vector3.Lerp(socket[j]+c-center,ring[j],blend);
            rows.Add(ring);
        }
        var mesh=BodyBoundaryLoft.Build(rows,true);
        return new(mesh.Mesh,mesh.Start,Array.Empty<FootDigit>());
    }
}
