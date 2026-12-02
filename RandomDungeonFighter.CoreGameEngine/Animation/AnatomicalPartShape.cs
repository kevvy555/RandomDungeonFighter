using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Dimensionless anatomical surfaces, scaled by the canonical RigPart.Size.
/// Ring radius is interpolated linearly along the axis. The exact shared ray proxy
/// is the capped circular profile; render polygons approximate it from within.</summary>
public static class AnatomicalPartShape
{
    public readonly record struct Ring(float Axis,float Radius);
    public sealed record Profile(IReadOnlyList<Ring> Rings,bool AlongDepth=false);
    private static Profile Make(params Ring[] rings)=>new(Array.AsReadOnly(rings));
    private static readonly Profile Torso=Make(new(-.5f,.32f),new(-.32f,.43f),new(-.1f,.34f),
        new(.18f,.5f),new(.36f,.47f),new(.5f,.31f));
    private static readonly Profile UpperArm=Make(new(-.5f,.29f),new(-.25f,.37f),
        new(.16f,.5f),new(.36f,.46f),new(.5f,.32f));
    private static readonly Profile Forearm=Make(new(-.5f,.24f),new(-.25f,.31f),
        new(.16f,.5f),new(.36f,.44f),new(.5f,.29f));
    private static readonly Profile Thigh=Make(new(-.5f,.29f),new(-.28f,.36f),
        new(.12f,.5f),new(.35f,.48f),new(.5f,.35f));
    private static readonly Profile Calf=Make(new(-.5f,.22f),new(-.25f,.29f),
        new(.1f,.5f),new(.31f,.45f),new(.5f,.3f));
    private static readonly Profile Palm=Make(new(-.5f,.35f),new(-.32f,.48f),
        new(0,.5f),new(.3f,.38f),new(.5f,.27f));
    private static readonly Profile Foot=Make(new(-.5f,.35f),new(-.35f,.5f),
        new(.02f,.47f),new(.3f,.36f),new(.5f,.25f));
    private static readonly Profile Digit=Make(new(-.5f,.15f),new(-.35f,.39f),
        new(0,.5f),new(.3f,.42f),new(.5f,.33f));
    private static readonly Profile Tail=Make(new(-.5f,.08f),new(-.2f,.22f),
        new(.15f,.38f),new(.5f,.5f)) with {AlongDepth=true};

    public static Profile? For(BodyPartType type)=>type switch
    {
        BodyPartType.Torso=>Torso,
        BodyPartType.UpperArm=>UpperArm,
        BodyPartType.LowerArm=>Forearm,
        BodyPartType.UpperLeg=>Thigh,
        BodyPartType.LowerLeg=>Calf,
        BodyPartType.Hand=>Palm,
        BodyPartType.Foot=>Foot,
        BodyPartType.Finger or BodyPartType.Toe or BodyPartType.Antenna=>Digit,
        BodyPartType.Tail=>Tail,
        _=>null
    };

    public static float? IntersectUnit(BodyPartType type,Vector3 origin,Vector3 direction)
    {
        if(!Valid(origin,direction))return null;
        if(For(type) is not { } profile)
            return IntersectUnit(origin,direction,PhysicalRigSnapshot.IsRounded(type));
        if(profile.AlongDepth)
        {
            origin=new(origin.X,origin.Z,-origin.Y);
            direction=new(direction.X,direction.Z,-direction.Y);
        }
        return IntersectProfile(profile,origin,direction);
    }

    public static float? IntersectUnit(Vector3 origin,Vector3 direction,bool rounded)
        =>!Valid(origin,direction)?null:rounded?Sphere(origin,direction):Box(origin,direction);

    private static bool Valid(Vector3 origin,Vector3 direction)
        =>float.IsFinite(origin.LengthSquared())&&float.IsFinite(direction.LengthSquared())&&direction.LengthSquared()>1e-16f;

    private static float? IntersectProfile(Profile profile,Vector3 o,Vector3 d)
    {
        var rings=profile.Rings;
        var best=float.PositiveInfinity;
        for(var i=0;i<rings.Count-1;i++)
        {
            var lo=rings[i];var hi=rings[i+1];
            var slope=(hi.Radius-lo.Radius)/(hi.Axis-lo.Axis);
            var radius=lo.Radius+slope*(o.Y-lo.Axis);
            if(o.Y>=lo.Axis&&o.Y<=hi.Axis&&o.X*o.X+o.Z*o.Z<=radius*radius)return 0;
            // x(t)^2+z(t)^2 = (r(y(t)))^2 for each capped conical band.
            var rd=slope*d.Y;
            var a=d.X*d.X+d.Z*d.Z-rd*rd;
            var b=2*(o.X*d.X+o.Z*d.Z-radius*rd);
            var c=o.X*o.X+o.Z*o.Z-radius*radius;
            void Candidate(float t)
            {
                if(!float.IsFinite(t)||t<0||t>=best)return;
                var y=o.Y+d.Y*t;
                if(y>=lo.Axis-.00001f&&y<=hi.Axis+.00001f)best=t;
            }
            if(Math.Abs(a)<1e-12f)
            {
                if(Math.Abs(b)>1e-12f)Candidate(-c/b);
            }
            else
            {
                var discriminant=b*b-4*a*c;
                if(discriminant>=0)
                {
                    var root=MathF.Sqrt(discriminant);
                    Candidate((-b-root)/(2*a));Candidate((-b+root)/(2*a));
                }
            }
        }
        if(Math.Abs(d.Y)>1e-12f)
        {
            foreach(var cap in new[]{rings[0],rings[^1]})
            {
                var t=(cap.Axis-o.Y)/d.Y;
                if(t<0||t>=best)continue;
                var x=o.X+d.X*t;var z=o.Z+d.Z*t;
                if(x*x+z*z<=cap.Radius*cap.Radius)best=t;
            }
        }
        return float.IsFinite(best)?best:null;
    }

    private static float? Sphere(Vector3 origin,Vector3 direction)
    {
        var a=direction.LengthSquared();
        var b=Vector3.Dot(origin,direction);
        var c=origin.LengthSquared()-.25f;
        if(c<=0)return 0;
        var discriminant=b*b-a*c;
        if(discriminant<0)return null;
        var t=(-b-MathF.Sqrt(discriminant))/a;
        return t>=0?t:null;
    }

    private static float? Box(Vector3 origin,Vector3 direction)
    {
        var enter=0f;var exit=float.PositiveInfinity;
        bool Axis(float o,float d)
        {
            if(Math.Abs(d)<1e-8f)return o>=-.5f&&o<=.5f;
            var a=(-.5f-o)/d;var b=(.5f-o)/d;
            enter=Math.Max(enter,Math.Min(a,b));exit=Math.Min(exit,Math.Max(a,b));
            return enter<=exit;
        }
        return Axis(origin.X,direction.X)&&Axis(origin.Y,direction.Y)&&Axis(origin.Z,direction.Z)?enter:null;
    }
}
