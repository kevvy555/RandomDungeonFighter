using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Conservative swept terrain clearance for a centered physical collision volume.
/// Dynamic entities and door panels are deliberately separate collision layers.</summary>
public sealed class TerrainMotionSolver(WorldVolumeQueries world, Func<SpatialCoordinate,float,bool>? isDynamicBlocked = null)
{
    public int SegmentSize => world.SegmentSize;

    public bool CanOccupy(SpatialCoordinate center,float radius)
    {
        if (!float.IsFinite(radius)||radius<=0) throw new ArgumentOutOfRangeException(nameof(radius));
        var minimum=SpatialCoordinateMath.Translate(center,SegmentSize,-radius,-radius,-radius);
        return world.HasClearance(minimum,2d*radius,2d*radius,2d*radius) &&
            !(isDynamicBlocked?.Invoke(center,radius)??false);
    }

    public SpatialCoordinate Sweep(SpatialCoordinate start,Vector3 displacement,float radius,bool slide=true)
    {
        var length=displacement.Length();
        if (!float.IsFinite(length)) throw new ArgumentException("Movement must be finite.",nameof(displacement));
        if(!float.IsFinite(radius)||radius<=0)throw new ArgumentOutOfRangeException(nameof(radius));
        if (length==0) return start;
        // A substep shorter than the thinnest physical voxel prevents skipping solid terrain.
        var steps=checked((int)Math.Ceiling(length/Math.Min(.2f,radius)));
        if(steps>10000)throw new ArgumentOutOfRangeException(nameof(displacement),"Movement step is too large.");
        var delta=displacement/steps;
        var current=start;
        for(var i=0;i<steps;i++)
        {
            var next=Translate(current,delta);
            if(CanOccupy(next,radius)) { current=next; continue; }
            if(!slide) { current=ApproachContact(current,delta,radius); break; }
            var before=current;
            current=TryAxis(current,new Vector3(delta.X,0,0),radius);
            current=TryAxis(current,new Vector3(0,delta.Y,0),radius);
            current=TryAxis(current,new Vector3(0,0,delta.Z),radius);
            if(current==before)break;
        }
        return current;
    }

    private SpatialCoordinate TryAxis(SpatialCoordinate start,Vector3 delta,float radius)
    {
        if(delta==Vector3.Zero)return start;
        var target=Translate(start,delta);
        return CanOccupy(target,radius)?target:ApproachContact(start,delta,radius);
    }

    private SpatialCoordinate ApproachContact(SpatialCoordinate start,Vector3 delta,float radius)
    {
        float low=0,high=1;
        for(var i=0;i<10;i++)
        {
            var mid=(low+high)*.5f;
            if(CanOccupy(Translate(start,delta*mid),radius))low=mid;
            else high=mid;
        }
        return Translate(start,delta*low);
    }

    private SpatialCoordinate Translate(SpatialCoordinate start,Vector3 delta)
        =>SpatialCoordinateMath.Translate(start,SegmentSize,delta.X,delta.Y,delta.Z);
}
