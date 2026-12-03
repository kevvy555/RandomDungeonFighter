using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct ArmMorphParameters(float UpperLength=.5f,float UpperThickness=.5f,
    float Deltoid=.5f,float Bicep=.5f,float Tricep=.5f,float ElbowWidth=.5f,
    float ForearmLength=.5f,float ForearmThickness=.5f,float ForearmMuscle=.5f,float WristWidth=.5f)
{
    public static ArmMorphParameters Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()
    {
        if(new[]{UpperLength,UpperThickness,Deltoid,Bicep,Tricep,ElbowWidth,ForearmLength,
            ForearmThickness,ForearmMuscle,WristWidth}.Any(v=>!float.IsFinite(v)||v<0||v>1))
            throw new ArgumentOutOfRangeException(nameof(ArmMorphParameters));
    }
}

public sealed record ArmMesh(BodySectionMesh Upper,BodySectionMesh Forearm,
    Vector3 Shoulder,Vector3 Elbow,Vector3 Wrist,Vector3 Axis,int Side);

/// <summary>Separate shoulder/upper-arm and forearm meshes in a relaxed
/// A-pose. Length and thickness affect geometry independently. The same
/// sampled elbow ring is supplied to both sections.</summary>
public static class ArmMeshGenerator
{
    public static ArmMesh Create(TorsoMesh torso,int side,ArmMorphParameters p)
    {
        ArgumentNullException.ThrowIfNull(torso);
        if(side is not (-1 or 1))throw new ArgumentOutOfRangeException(nameof(side));
        p.Validate();
        var socket=BodyBoundaryLoft.Boundary(torso.Mesh,side>0?torso.LeftShoulder:torso.RightShoulder);
        var origin=BodyBoundaryLoft.Center(socket);
        var outward=Vector3.UnitX*side;
        var axis=Vector3.Normalize(new Vector3(side*.46f,-.888f,0));
        var shoulder=origin+outward*.035f;
        var elbow=shoulder+axis*(.29f*Scale(p.UpperLength,.30f));
        var wrist=elbow+axis*(.255f*Scale(p.ForearmLength,.30f));
        var elbowRadius=.030f*Scale(p.ElbowWidth,.30f);
        var wristRadius=.024f*Scale(p.WristWidth,.30f);
        Vector3[] Ring(Vector3 center,Vector3 direction,float a,float b)
            =>BodyBoundaryLoft.Ellipse(socket,center,outward,direction,a,b);
        var joint=Ring(elbow,axis,elbowRadius,elbowRadius*.95f);
        var upper=new List<Vector3[]>{socket, Ring(shoulder,outward,.054f*Scale(p.Deltoid,.25f),.054f*Scale(p.Deltoid,.25f))};
        for(var i=1;i<16;i++)
        {
            var t=i/16f;
            var direction=Vector3.Normalize(Vector3.Lerp(outward,axis,Math.Clamp(t*4,0,1)));
            var bulge=MathF.Sin(MathF.PI*t);
            var radius=.048f*(1-t)+elbowRadius*t+.014f*bulge*Scale(p.UpperThickness,.35f);
            var row=Ring(Vector3.Lerp(shoulder,elbow,t),direction,radius,radius*.92f);
            var center=Vector3.Lerp(shoulder,elbow,t);
            for(var j=0;j<row.Length;j++)
            {
                var front=Math.Clamp((row[j].Z-center.Z)/radius,-1,1);
                var muscle=front>0?p.Bicep:p.Tricep;
                row[j]+=Vector3.UnitZ*(front*bulge*.012f*Scale(muscle,.65f));
            }
            upper.Add(row);
        }
        upper.Add(joint);
        var lower=new List<Vector3[]>{joint};
        for(var i=1;i<16;i++)
        {
            var t=i/16f;
            var bulge=MathF.Sin(MathF.PI*MathF.Pow(t,.65f));
            var radius=elbowRadius*(1-t)+wristRadius*t+.015f*bulge*Scale(p.ForearmThickness,.4f);
            lower.Add(Ring(Vector3.Lerp(elbow,wrist,t),axis,radius,radius*(.88f+.18f*p.ForearmMuscle*bulge)));
        }
        lower.Add(Ring(wrist,axis,wristRadius,wristRadius*.72f));
        return new ArmMesh(BodyBoundaryLoft.Build(upper),BodyBoundaryLoft.Build(lower),
            shoulder,elbow,wrist,axis,side);
    }

    private static float Scale(float value,float range)=>1+(value-.5f)*2*range;
}
