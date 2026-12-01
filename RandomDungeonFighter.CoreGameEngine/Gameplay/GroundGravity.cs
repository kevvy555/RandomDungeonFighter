using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Collision-swept signed vertical velocity in physical tiles/second.
/// Positive internal speed is downward; the supplied up vector defines the local frame.</summary>
public sealed class GroundGravity
{
    public const float TerminalFallSpeed=6;
    public const float Acceleration=24;
    public const float NominalJumpHeight=.5f;
    public static float JumpLaunchSpeed=>MathF.Sqrt(2*Acceleration*NominalJumpHeight);
    public static float NominalJumpDuration=>2*JumpLaunchSpeed/Acceleration;
    private float _speed;

    public float Speed=>Math.Max(0,_speed);
    public float UpwardSpeed=>Math.Max(0,-_speed);

    public void Restore(float speed,float upwardSpeed=0)
    {
        if(!float.IsFinite(speed)||speed<0||speed>TerminalFallSpeed)
            throw new ArgumentOutOfRangeException(nameof(speed));
        if(!float.IsFinite(upwardSpeed)||upwardSpeed<0||upwardSpeed>JumpLaunchSpeed||speed>0&&upwardSpeed>0)
            throw new ArgumentOutOfRangeException(nameof(upwardSpeed));
        _speed=speed-upwardSpeed;
    }

    public void Reset()=>_speed=0;
    public void LaunchJump()=>_speed=-JumpLaunchSpeed;

    private readonly record struct Shape(float Radius,AnatomicalCollisionEnvelope? Envelope=null)
    {
        public bool CanOccupy(TerrainMotionSolver solver,SpatialCoordinate center,Vector3 up)=>Envelope is { } e
            ?solver.CanOccupy(center,e,up):solver.CanOccupy(center,Radius);
        public SpatialCoordinate Sweep(TerrainMotionSolver solver,SpatialCoordinate center,Vector3 delta,Vector3 up)=>Envelope is { } e
            ?solver.Sweep(center,delta,e,up,false):solver.Sweep(center,delta,Radius,false);
    }

    public static bool HasSupport(TerrainMotionSolver solver,SpatialCoordinate center,float radius,Vector3 up)
        =>HasSupport(solver,center,new Shape(radius),up);

    public static bool HasSupport(TerrainMotionSolver solver,SpatialCoordinate center,AnatomicalCollisionEnvelope envelope,Vector3 up)
        =>HasSupport(solver,center,new Shape(envelope.Radius,envelope),up);

    private static bool HasSupport(TerrainMotionSolver solver,SpatialCoordinate center,Shape shape,Vector3 up)
    {
        up=Vector3.Normalize(up);
        var below=SpatialCoordinateMath.Translate(center,solver.SegmentSize,-up.X*.025,-up.Y*.025,-up.Z*.025);
        return !shape.CanOccupy(solver,below,up);
    }

    public SpatialCoordinate Step(TerrainMotionSolver solver,SpatialCoordinate center,float radius,Vector3 up,float seconds)
        =>Step(solver,center,new Shape(radius),up,seconds);

    public SpatialCoordinate Step(TerrainMotionSolver solver,SpatialCoordinate center,AnatomicalCollisionEnvelope envelope,Vector3 up,float seconds)
        =>Step(solver,center,new Shape(envelope.Radius,envelope),up,seconds);

    private SpatialCoordinate Step(TerrainMotionSolver solver,SpatialCoordinate center,Shape shape,Vector3 up,float seconds)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(!float.IsFinite(up.LengthSquared())||up.LengthSquared()<.0001f)throw new ArgumentOutOfRangeException(nameof(up));
        if(seconds==0)return center;
        up=Vector3.Normalize(up);
        return _speed<0?StepUp(solver,center,shape,up,seconds):StepDown(solver,center,shape,up,seconds);
    }

    private SpatialCoordinate StepUp(TerrainMotionSolver solver,SpatialCoordinate center,Shape shape,Vector3 up,float seconds)
    {
        var initial=-_speed;
        // Do not sweep a single net displacement across the apex: a ceiling
        // could be hit during ascent even if the final position is lower.
        var ascent=Math.Min(seconds,initial/Acceleration);
        var travel=initial*ascent-.5f*Acceleration*ascent*ascent;
        var result=shape.Sweep(solver,center,up*travel,up);
        var actual=DistanceAlong(result,center,solver.SegmentSize,up);
        if(actual+.0001f<travel)
        {
            // Collision ends ascent at the contact time, not at the end of
            // the planned arc. Gravity applies during the remaining interval.
            var time=(initial-MathF.Sqrt(Math.Max(0,initial*initial-2*Acceleration*Math.Max(0,actual))))/Acceleration;
            Reset();
            return StepDown(solver,result,shape,up,Math.Max(0,seconds-time));
        }
        _speed=ascent>=initial/Acceleration?0:Math.Min(0,-initial+Acceleration*ascent);
        return seconds>ascent?StepDown(solver,result,shape,up,seconds-ascent):result;
    }

    private SpatialCoordinate StepDown(TerrainMotionSolver solver,SpatialCoordinate center,Shape shape,Vector3 up,float seconds)
    {
        if(seconds<=0)return center;
        if(HasSupport(solver,center,shape,up))
        {
            Reset();
            var settle=Math.Min(.025f,.5f*Acceleration*seconds*seconds);
            return shape.Sweep(solver,center,-up*settle,up);
        }
        // Integrate acceleration only until terminal velocity, then integrate
        // the constant-speed remainder. This is independent of frame partition.
        var accelerating=Math.Min(seconds,Math.Max(0,(TerminalFallSpeed-_speed)/Acceleration));
        var travel=_speed*accelerating+.5f*Acceleration*accelerating*accelerating+
            TerminalFallSpeed*(seconds-accelerating);
        _speed=Math.Min(TerminalFallSpeed,_speed+Acceleration*accelerating);
        var result=shape.Sweep(solver,center,-up*travel,up);
        if(DistanceAlong(result,center,solver.SegmentSize,-up)+.0001f<travel)Reset();
        return result;
    }

    private static float DistanceAlong(SpatialCoordinate result,SpatialCoordinate start,int size,Vector3 direction)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(result,start,size);
        return (float)(x*direction.X+y*direction.Y+z*direction.Z);
    }
}
