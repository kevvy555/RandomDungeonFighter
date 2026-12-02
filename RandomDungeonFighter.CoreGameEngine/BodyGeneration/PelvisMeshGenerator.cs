using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct PelvisMorphParameters(float Width,float Depth,float HipWidth,
    float ButtockSize,float ButtockDefinition,float WaistTaper,float LegSpacing)
{
    public static PelvisMorphParameters Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(Width,Depth,HipWidth,ButtockSize,ButtockDefinition,WaistTaper,LegSpacing);
}

internal static class LowerBodyMorphRange
{
    internal static void Validate(params float[] values)
    {
        if(values.Any(v=>!float.IsFinite(v)||v<0||v>1))throw new ArgumentOutOfRangeException(nameof(values));
    }
    internal static float Scale(float v,float range)=>1+(v-.5f)*2*range;
}

public sealed record PelvisMesh(MorphMesh Mesh,IReadOnlyList<int> Waist,
    IReadOnlyList<int> LeftHip,IReadOnlyList<int> RightHip,Vector3 LeftPivot,Vector3 RightPivot);

/// <summary>One connected branching pelvis with a shared crotch bridge and
/// separate open hip sockets. The incoming morphed waist is copied exactly.</summary>
public static class PelvisMeshGenerator
{
    public static PelvisMesh Create(TorsoMesh torso,PelvisMorphParameters p)
    {
        ArgumentNullException.ThrowIfNull(torso);p.Validate();
        var waist=BodyBoundaryLoft.Boundary(torso.Mesh,torso.Waist);
        if(waist.Length!=64)throw new ArgumentException("An open 64-sample waist is required.");
        var origin=BodyBoundaryLoft.Center(waist);
        var width=.185f*LowerBodyMorphRange.Scale(p.Width,.22f)*LowerBodyMorphRange.Scale(p.HipWidth,.15f);
        var depth=.095f*LowerBodyMorphRange.Scale(p.Depth,.25f);
        var spacing=.095f*LowerBodyMorphRange.Scale(p.LegSpacing,.22f)*LowerBodyMorphRange.Scale(p.Width,.15f);
        var rows=new List<Vector3[]>{waist};
        for(var r=1;r<=12;r++)
        {
            var t=r/12f;
            var u=t*t*(3-2*t);
            rows.Add(Enumerable.Range(0,64).Select(i=>
            {
                var angle=MathF.Tau*i/64;
                var x=MathF.Sin(angle);var z=MathF.Cos(angle);
                var glute=MathF.Max(0,-z)*MathF.Abs(x);
                var end=origin+new Vector3(x*width,-.125f,z*depth-.030f*glute*LowerBodyMorphRange.Scale(p.ButtockSize,.55f));
                var mid=MathF.Sin(MathF.PI*t);
                var q=Vector3.Lerp(waist[i],end,u);
                q.Y=origin.Y-.125f*t;
                q.X*=1-.15f*(p.WaistTaper-.5f)*2*mid;
                q.Z-=.012f*glute*mid*LowerBodyMorphRange.Scale(p.ButtockDefinition,.8f);
                return q;
            }).ToArray());
        }
        var shell=BodyBoundaryLoft.Build(rows);
        var vertices=shell.Mesh.Vertices.ToList();var indices=shell.Mesh.Indices.ToList();
        var bottom=shell.End;
        var bridge=new List<int>();
        for(var i=1;i<16;i++)
        {
            var t=i/16f;
            var q=Vector3.Lerp(vertices[bottom[32]],vertices[bottom[0]],t);
            q.Y+=.025f*MathF.Sin(MathF.PI*t);
            bridge.Add(vertices.Count);vertices.Add(q);
        }
        var leftLoop=bottom.Take(33).Concat(bridge).ToArray();
        var rightLoop=bottom.Skip(32).Concat(bottom.Take(1)).Concat(bridge.AsEnumerable().Reverse()).ToArray();
        var lp=origin+new Vector3(spacing,-.185f,0);
        var rp=origin+new Vector3(-spacing,-.185f,0);
        var left=AppendSocket(leftLoop,lp);var right=AppendSocket(rightLoop,rp);
        return new(new MorphMesh(vertices,indices),shell.Start,Array.AsReadOnly(left),Array.AsReadOnly(right),lp,rp);

        int[] AppendSocket(int[] loop,Vector3 pivot)
        {
            var socket=loop.Select(i=>vertices[i]).ToArray();
            var radius=Math.Min(spacing*.86f,width*.43f);
            // Keep the lateral radius bounded by leg spacing even when the
            // original socket phase is diagonal and depth is extreme.
            var end=BodyBoundaryLoft.Ellipse(socket,Vector3.Zero,-Vector3.UnitY,-Vector3.UnitY,1,1)
                .Select(v=>pivot+new Vector3(v.X*radius,0,v.Z*depth*.80f)).ToArray();
            var joint=BodyBoundaryLoft.Build(new[]{socket,
                socket.Zip(end,(a,b)=>Vector3.Lerp(a,b,.55f)).ToArray(),end});
            var offset=vertices.Count;
            vertices.AddRange(joint.Mesh.Vertices.Skip(loop.Length));
            foreach(var i in joint.Mesh.Indices)indices.Add(i<loop.Length?loop[i]:offset+i-loop.Length);
            return joint.End.Select(i=>offset+i-loop.Length).ToArray();
        }
    }
}
