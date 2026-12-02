using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

/// <summary>One small chain controls a ribbon bundle, not every visual strand.</summary>
public sealed class HairGuide
{
    public HairRoot Root {get;}
    public Vector3[] Rest {get;}
    public Vector3[] Points {get;}
    private readonly Vector3[] _previous;
    public HairGuide(HairRoot root,Vector3 position,Vector3 normal,HairSettings settings,int segments)
    {
        Root=root;Rest=new Vector3[segments+1];
        var desired=new Vector3((settings.Direction-.5f)*1.6f,-1,-.15f);
        if(root.Region==HairRegion.Brows)desired=new(MathF.Sign(position.X),.18f,-.15f);
        if(root.Region==HairRegion.ScalpTop&&settings.Direction>.8f)desired=Vector3.UnitY;
        var tangent=desired-normal*Vector3.Dot(desired,normal);
        tangent=Unit(tangent,Unit(Vector3.Cross(normal,Vector3.UnitX),Vector3.UnitY));
        var across=Unit(Vector3.Cross(normal,tangent),Vector3.UnitX);
        for(var i=0;i<=segments;i++)
        {
            var t=i/(float)segments;
            var upright=.45f+settings.Stiffness*.8f;
            var wave=(MathF.Sin(t*MathF.Tau*2+root.CurlPhase)-MathF.Sin(root.CurlPhase))*t*settings.Curl*.095f;
            var clump=MathF.Sin(position.X*8+position.Z*6)*settings.Clumping*.08f*t*t;
            Rest[i]=position+normal*(root.Length*upright*t/(1+2*t))
                +tangent*(root.Length*t*t)+across*((wave+clump)*root.Length);
        }
        Points=(Vector3[])Rest.Clone();_previous=(Vector3[])Rest.Clone();
    }

    internal static Vector3 Unit(Vector3 v,Vector3 fallback)=>v.LengthSquared()>1e-12f?Vector3.Normalize(v):fallback;

    public void Reset(){Array.Copy(Rest,Points,Rest.Length);Array.Copy(Rest,_previous,Rest.Length);}

    // Fixed bounded dt, pinned root, distance constraints and conservative
    // ellipsoid exclusion. This is a preview approximation, not mesh collision.
    public void Step(float dt,float stiffness,Vector3 acceleration,Vector3? radii)
    {
        if(!float.IsFinite(dt)||dt<0||dt>.05f||!MorphMesh.Finite(acceleration)||
           (radii is { } r&&(!MorphMesh.Finite(r)||r.X<=0||r.Y<=0||r.Z<=0))||
           !float.IsFinite(stiffness)||stiffness<0||stiffness>1)
            throw new ArgumentOutOfRangeException(nameof(dt));
        Points[0]=Rest[0];_previous[0]=Rest[0];
        for(var i=1;i<Points.Length;i++)
        {
            var current=Points[i];
            var next=current+(current-_previous[i])*.88f+acceleration*(dt*dt);
            _previous[i]=current;
            Points[i]=Vector3.Lerp(next,Rest[i],(.05f+.6f*stiffness)*dt*20);
        }
        for(var iteration=0;iteration<3;iteration++)
        {
            for(var i=1;i<Points.Length;i++)
            {
                var length=Vector3.Distance(Rest[i-1],Rest[i]);
                var delta=Points[i]-Points[i-1];
                Points[i]=Points[i-1]+Unit(delta,Unit(Rest[i]-Rest[i-1],Vector3.UnitY))*length;
                if(radii is { } radius)
                {
                    var local=Points[i]/radius;
                    if(local.LengthSquared()<1)Points[i]=Unit(local,Vector3.UnitY)*radius;
                }
            }
        }
    }
}
