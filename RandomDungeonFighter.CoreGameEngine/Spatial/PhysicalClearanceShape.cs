using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Doors;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Explicit clearance contract. Legacy terrain uses a cube and actor
/// overlap a sphere; anatomical movement uses the same conservative AABB for
/// terrain and dynamic overlap. No implicit scale conversion.</summary>
public readonly record struct PhysicalClearanceShape
{
    public float Radius {get;}
    public AnatomicalCollisionEnvelope? Anatomy {get;}
    public Vector3 Up {get;}
    public Vector3 HalfExtents=>Anatomy is { } e?e.ConservativeHalfExtents(Up):new Vector3(Radius);
    public float HalfHeight=>Anatomy?.HalfHeight??Radius;
    public PhysicalClearanceShape(float radius)
    {
        if(!float.IsFinite(radius)||radius<=0)throw new ArgumentOutOfRangeException(nameof(radius));
        Radius=radius;Anatomy=null;Up=Vector3.UnitZ;
    }
    public PhysicalClearanceShape(AnatomicalCollisionEnvelope envelope,Vector3 up)
    {
        envelope.Validate();
        if(!float.IsFinite(up.LengthSquared())||up.LengthSquared()<1e-8f)throw new ArgumentOutOfRangeException(nameof(up));
        Radius=envelope.Radius;Anatomy=envelope;Up=Vector3.Normalize(up);
    }
    public bool CanOccupy(TerrainMotionSolver solver,SpatialCoordinate p)=>Anatomy is { } e
        ?solver.CanOccupy(p,e,Up):solver.CanOccupy(p,Radius);
    public SpatialCoordinate Sweep(TerrainMotionSolver solver,SpatialCoordinate p,Vector3 delta,bool slide=true)
        =>Anatomy is { } e?solver.Sweep(p,delta,e,Up,slide):solver.Sweep(p,delta,Radius,slide);
    public bool Overlaps(PhysicalDoorPanel panel,SpatialCoordinate p,int size)
        =>Anatomy.HasValue?panel.Overlaps(p,HalfExtents,size):panel.Overlaps(p,Radius,size);
    public bool Overlaps(Vector3 delta,PhysicalClearanceShape other)
    {
        if(!Anatomy.HasValue&&!other.Anatomy.HasValue)
        {
            var r=Radius+other.Radius;
            return delta.LengthSquared()<r*r*(1-1e-6f);
        }
        var half=HalfExtents+other.HalfExtents;
        var d=Vector3.Abs(delta);
        return d.X<half.X-1e-7f&&d.Y<half.Y-1e-7f&&d.Z<half.Z-1e-7f;
    }
    public float Separation(Vector3 delta,PhysicalClearanceShape other,Vector2 normal)
    {
        if(!Anatomy.HasValue&&!other.Anatomy.HasValue)
        {
            var r=Radius+other.Radius;
            return Math.Max(0,MathF.Sqrt(Math.Max(0,r*r-delta.Z*delta.Z))-new Vector2(delta.X,delta.Y).Length());
        }
        var half=HalfExtents+other.HalfExtents;
        static float Exit(float offset,float direction,float extent)=>Math.Abs(direction)<1e-8f
            ?float.PositiveInfinity:Math.Max(0,(MathF.CopySign(extent,direction)-offset)/direction);
        return Math.Min(Exit(delta.X,normal.X,half.X),Exit(delta.Y,normal.Y,half.Y));
    }
    public bool SweptConflict(Vector3 initial,Vector3 final,PhysicalClearanceShape other)
    {
        var delta=final-initial;
        if(!Anatomy.HasValue&&!other.Anatomy.HasValue)
        {
            var r=Radius+other.Radius;var limit=r*r*(1-1e-6f);
            if(initial.LengthSquared()<limit)
                return Vector3.Dot(initial,delta)<-1e-7f||final.LengthSquared()<limit;
            var length=delta.LengthSquared();
            if(length<1e-12f)return false;
            var t=Math.Clamp(-Vector3.Dot(initial,delta)/length,0,1);
            return (initial+delta*t).LengthSquared()<limit;
        }
        var half=HalfExtents+other.HalfExtents-new Vector3(1e-7f);
        if(Overlaps(initial,other))
            return Overlaps(final,other)||Vector3.Dot(initial,delta)<-1e-7f;
        return PhysicalSight.IntersectsBox(initial,delta,-half,half);
    }
}
