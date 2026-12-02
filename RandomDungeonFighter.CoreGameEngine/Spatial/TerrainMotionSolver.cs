using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Conservative swept terrain clearance for a centered physical collision volume.
/// Dynamic entities and door panels are deliberately separate collision layers.</summary>
public sealed class TerrainMotionSolver(WorldVolumeQueries world, Func<SpatialCoordinate,float,bool>? isDynamicBlocked = null,
    Func<SpatialCoordinate,Vector3,bool>? isEnvelopeBlocked = null)
{
    private readonly record struct Clearance(Vector3 HalfExtents,float StepRadius,bool Anatomy);
    public int SegmentSize => world.SegmentSize;

    public bool CanOccupy(SpatialCoordinate center,float radius)
        =>CanOccupy(center,Legacy(radius));

    public SpatialCoordinate Sweep(SpatialCoordinate start,Vector3 displacement,float radius,bool slide=true)
        =>Sweep(start,displacement,Legacy(radius),slide);

    // The envelope-aware callback must be supplied wherever dynamic obstacles
    // exist. A legacy-only callback cannot silently receive a truncated shape.
    public bool CanOccupyAnatomyTerrain(SpatialCoordinate center,AnatomicalCollisionEnvelope envelope,Vector3 up)
        =>CanOccupy(center,Anatomy(envelope,up));

    public SpatialCoordinate SweepAnatomyTerrain(SpatialCoordinate start,Vector3 displacement,
        AnatomicalCollisionEnvelope envelope,Vector3 up,bool slide=true)
        =>Sweep(start,displacement,Anatomy(envelope,up),slide);

    public bool CanOccupy(SpatialCoordinate center,AnatomicalCollisionEnvelope envelope,Vector3 up)
        =>CanOccupy(center,Anatomy(envelope,up));

    public SpatialCoordinate Sweep(SpatialCoordinate start,Vector3 displacement,
        AnatomicalCollisionEnvelope envelope,Vector3 up,bool slide=true)
        =>Sweep(start,displacement,Anatomy(envelope,up),slide);

    /// <summary>Check a change of up axis at a fixed center, including
    /// intermediate orientations and the same dynamic collision layer.</summary>
    public bool CanReorient(SpatialCoordinate center,AnatomicalCollisionEnvelope envelope,
        Vector3 fromUp,Vector3 toUp)
        =>CanOccupy(center,RotationClearance(envelope,fromUp,toUp));

    /// <summary>All-or-nothing bounded motion through a frame transition.
    /// Reserve the entire rotational envelope throughout the existing sweep.
    /// This is intentionally conservative: never commit a partial move with
    /// an orientation the caller cannot represent.</summary>
    public bool TrySweepReoriented(SpatialCoordinate start,SpatialCoordinate destination,
        AnatomicalCollisionEnvelope envelope,Vector3 fromUp,Vector3 toUp,out SpatialCoordinate reached)
    {
        reached=start;
        var shape=RotationClearance(envelope,fromUp,toUp);
        if(!CanOccupy(start,shape)||!CanOccupy(destination,shape))return false;
        var delta=PhysicalSight.Difference(destination,start,SegmentSize);
        var swept=Sweep(start,delta,shape,false);
        if(PhysicalSight.Difference(destination,swept,SegmentSize).LengthSquared()>1e-10f)return false;
        reached=destination;
        return true;
    }

    private Clearance RotationClearance(AnatomicalCollisionEnvelope envelope,Vector3 fromUp,Vector3 toUp)
    {
        // Reuse the anatomy callback guard; a radius-only obstacle provider
        // must not accidentally permit a rotated anatomical body.
        var shape=Anatomy(envelope,fromUp);
        return shape with { HalfExtents=envelope.ReorientationHalfExtents(fromUp,toUp) };
    }

    private static Clearance Legacy(float radius)
    {
        if(!float.IsFinite(radius)||radius<=0)throw new ArgumentOutOfRangeException(nameof(radius));
        return new(new Vector3(radius),radius,false);
    }

    private Clearance Anatomy(AnatomicalCollisionEnvelope envelope,Vector3 up)
    {
        if(isDynamicBlocked is not null&&isEnvelopeBlocked is null)
            throw new InvalidOperationException("Anatomical clearance requires an envelope-aware dynamic collision contract.");
        return new(envelope.ConservativeHalfExtents(up),envelope.Radius,true);
    }

    private bool CanOccupy(SpatialCoordinate center,Clearance shape)
    {
        var half=shape.HalfExtents;
        var minimum=SpatialCoordinateMath.Translate(center,SegmentSize,-half.X,-half.Y,-half.Z);
        if(!world.HasClearance(minimum,2d*half.X,2d*half.Y,2d*half.Z))return false;
        // When both contracts are installed, choose by shape. Applying the
        // anatomical AABB to legacy spheres would change established movement.
        return shape.Anatomy||isDynamicBlocked is null
            ?!(isEnvelopeBlocked?.Invoke(center,half)??false)
            :!isDynamicBlocked(center,shape.StepRadius);
    }

    private SpatialCoordinate Sweep(SpatialCoordinate start,Vector3 displacement,Clearance shape,bool slide)
    {
        var length=displacement.Length();
        if (!float.IsFinite(length)) throw new ArgumentException("Movement must be finite.",nameof(displacement));
        if (length==0) return start;
        // A substep shorter than the thinnest physical voxel prevents skipping solid terrain.
        var steps=checked((int)Math.Ceiling(length/Math.Min(.2f,shape.StepRadius)));
        if(steps>10000)throw new ArgumentOutOfRangeException(nameof(displacement),"Movement step is too large.");
        var delta=displacement/steps;
        var current=start;
        for(var i=0;i<steps;i++)
        {
            var next=Translate(current,delta);
            if(CanOccupy(next,shape)) { current=next; continue; }
            if(!slide) { current=ApproachContact(current,delta,shape); break; }
            var before=current;
            current=TryAxis(current,new Vector3(delta.X,0,0),shape);
            current=TryAxis(current,new Vector3(0,delta.Y,0),shape);
            current=TryAxis(current,new Vector3(0,0,delta.Z),shape);
            if(current==before)break;
        }
        return current;
    }

    private SpatialCoordinate TryAxis(SpatialCoordinate start,Vector3 delta,Clearance shape)
    {
        if(delta==Vector3.Zero)return start;
        var target=Translate(start,delta);
        return CanOccupy(target,shape)?target:ApproachContact(start,delta,shape);
    }

    private SpatialCoordinate ApproachContact(SpatialCoordinate start,Vector3 delta,Clearance shape)
    {
        float low=0,high=1;
        for(var i=0;i<10;i++)
        {
            var mid=(low+high)*.5f;
            if(CanOccupy(Translate(start,delta*mid),shape))low=mid;
            else high=mid;
        }
        return Translate(start,delta*low);
    }

    private SpatialCoordinate Translate(SpatialCoordinate start,Vector3 delta)
        =>SpatialCoordinateMath.Translate(start,SegmentSize,delta.X,delta.Y,delta.Z);
}
