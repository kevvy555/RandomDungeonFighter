using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct LegMorphParameters(float UpperLength,float LowerLength,float ThighThickness,
    float ThighMuscularity,float KneeSize,float CalfThickness,float CalfMuscularity,float ShinDefinition,
    float AnkleThickness,float Fat,float Curvature)
{
    public static LegMorphParameters Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(UpperLength,LowerLength,ThighThickness,ThighMuscularity,
        KneeSize,CalfThickness,CalfMuscularity,ShinDefinition,AnkleThickness,Fat,Curvature);
}

public sealed record LegMesh(BodySectionMesh Upper,BodySectionMesh Lower,Vector3 Hip,
    Vector3 Knee,Vector3 Ankle,int Side);

/// <summary>Independent contoured thigh and shin surfaces with a shared knee
/// loop, deterministic phase and rest pivots derived from current proportions.</summary>
public static class LegMeshGenerator
{
    public static LegMesh Create(PelvisMesh pelvis,int side,LegMorphParameters p,HumanoidStance stance=HumanoidStance.Plantigrade)
    {
        ArgumentNullException.ThrowIfNull(pelvis);p.Validate();
        if(!Enum.IsDefined(stance))throw new ArgumentOutOfRangeException(nameof(stance));
        if(side is not (-1 or 1))throw new ArgumentOutOfRangeException(nameof(side));
        var socket=BodyBoundaryLoft.Boundary(pelvis.Mesh,side>0?pelvis.LeftHip:pelvis.RightHip);
        var hip=side>0?pelvis.LeftPivot:pelvis.RightPivot;
        var knee=hip+new Vector3(side*.035f*(p.Curvature-.5f)*2,
            -.42f*LowerBodyMorphRange.Scale(p.UpperLength,.30f),.012f);
        var ankle=hip+new Vector3(side*.012f,
            knee.Y-hip.Y-.40f*LowerBodyMorphRange.Scale(p.LowerLength,.30f),-.008f);
        if(stance==HumanoidStance.Digitigrade)
        {
            knee+=new Vector3(0,.045f,.070f);
            ankle+=new Vector3(0,.17f,-.10f);
        }
        var kr=.043f*LowerBodyMorphRange.Scale(p.KneeSize,.30f);
        var ar=.028f*LowerBodyMorphRange.Scale(p.AnkleThickness,.28f);
        var joint=Ring(knee,kr,kr*.92f);
        // Local patella contour on the shared knee loop, not a separate joint.
        for(var j=0;j<joint.Length;j++)
            joint[j].Z+=.007f*MathF.Pow(Math.Clamp((joint[j].Z-knee.Z)/kr,0,1),4)*LowerBodyMorphRange.Scale(p.KneeSize,.30f);
        var end=Ring(ankle,ar,ar*.88f);
        var upper=new List<Vector3[]>{socket};
        var startRadius=socket.Max(v=>MathF.Abs(v.X-hip.X));
        for(var i=1;i<20;i++)
        {
            var t=i/20f;var bulge=MathF.Sin(MathF.PI*t);
            var center=Vector3.Lerp(hip,knee,t);
            var radius=startRadius*(1-t)+kr*t+.022f*bulge*LowerBodyMorphRange.Scale(p.ThighThickness,.45f);
            radius+=.009f*bulge*LowerBodyMorphRange.Scale(p.Fat,.7f);
            var row=Ring(center,radius,radius*.94f);
            for(var j=0;j<row.Length;j++)
            {
                var front=Math.Clamp((row[j].Z-center.Z)/radius,0,1);
                row[j].Z+=.016f*front*bulge*LowerBodyMorphRange.Scale(p.ThighMuscularity,.7f);
                row[j].Z+=.007f*MathF.Pow(front,4)*MathF.Exp(-MathF.Pow((1-t)/.12f,2))*LowerBodyMorphRange.Scale(p.KneeSize,.30f);
                row[j]=Vector3.Lerp(socket[j]+(center-hip),row[j],Math.Clamp(t*5,0,1));
            }
            upper.Add(row);
        }
        upper.Add(joint);
        var lower=new List<Vector3[]>{joint};
        for(var i=1;i<20;i++)
        {
            var t=i/20f;var bulge=MathF.Sin(MathF.PI*MathF.Pow(t,.62f));
            var center=Vector3.Lerp(knee,ankle,t);
            var radius=kr*(1-t)+ar*t+.021f*bulge*LowerBodyMorphRange.Scale(p.CalfThickness,.45f);
            radius+=.006f*bulge*LowerBodyMorphRange.Scale(p.Fat,.7f);
            var row=Ring(center,radius,radius*.84f);
            for(var j=0;j<row.Length;j++)
            {
                var front=Math.Clamp((row[j].Z-center.Z)/radius,-1,1);
                row[j].Z+=front*bulge*(front<0?.020f*LowerBodyMorphRange.Scale(p.CalfMuscularity,.7f):
                    .009f*LowerBodyMorphRange.Scale(p.ShinDefinition,.8f));
                row[j].Z+=.007f*MathF.Pow(Math.Max(0,front),4)*MathF.Exp(-MathF.Pow(t/.12f,2))*LowerBodyMorphRange.Scale(p.KneeSize,.30f);
            }
            lower.Add(row);
        }
        lower.Add(end);
        return new(BodyBoundaryLoft.Build(upper),BodyBoundaryLoft.Build(lower),hip,knee,ankle,side);

        Vector3[] Ring(Vector3 center,float width,float depth)
            =>BodyBoundaryLoft.Ellipse(socket,center,-Vector3.UnitY,-Vector3.UnitY,width,depth);
    }
}
