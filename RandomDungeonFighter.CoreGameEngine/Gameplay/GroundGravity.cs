using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Ground support and bounded falling in physical tiles. Gravity direction is supplied by the active context.</summary>
public sealed class GroundGravity
{
    // The old physical settling speed was six tiles/sec. Retain it as the fall cap;
    // accelerate to it over a quarter second rather than moving at full speed instantly.
    private const float FallCap=6;
    private const float Acceleration=24;
    private float _speed;

    public float Speed=>_speed;
    public void Restore(float speed)
    {
        if(!float.IsFinite(speed)||speed<0||speed>FallCap)throw new ArgumentOutOfRangeException(nameof(speed));
        _speed=speed;
    }
    public void Reset()=>_speed=0;

    public static bool HasSupport(TerrainMotionSolver solver,SpatialCoordinate center,float radius,Vector3 up)
    {
        up=Vector3.Normalize(up);
        var below=SpatialCoordinateMath.Translate(center,solver.SegmentSize,-up.X*.025,-up.Y*.025,-up.Z*.025);
        return !solver.CanOccupy(below,radius);
    }

    public SpatialCoordinate Step(TerrainMotionSolver solver,SpatialCoordinate center,float radius,Vector3 up,float seconds)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(!float.IsFinite(up.LengthSquared())||up.LengthSquared()<.0001f)throw new ArgumentOutOfRangeException(nameof(up));
        if(seconds==0)return center;
        up=Vector3.Normalize(up);
        if(HasSupport(solver,center,radius,up))
        {
            // The support probe is a tolerance, not an invisible floor.
            // Finish settling toward real swept contact using a bounded
            // displacement; otherwise a navigation waypoint at the actual
            // floor can remain unreachable by a fraction of a tile.
            Reset();
            var settle=Math.Min(.025f,.5f*Acceleration*seconds*seconds);
            return solver.Sweep(center,-up*settle,radius,false);
        }
        var before=_speed;
        _speed=Math.Min(FallCap,_speed+Acceleration*seconds);
        var travel=(before+_speed)*.5f*seconds;
        var result=solver.Sweep(center,-up*travel,radius,false);
        var actual=SpatialCoordinateMath.RelativeTo(result,center,solver.SegmentSize);
        if(Math.Sqrt(actual.X*actual.X+actual.Y*actual.Y+actual.Z*actual.Z)+.001<travel)
            Reset();
        return result;
    }
}
