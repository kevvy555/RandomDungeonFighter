using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Transient presentation-only camera inspection. Never changes the simulation position.</summary>
public readonly record struct WorldCameraState(float Yaw,float Pitch,float FieldOfView,bool FirstPerson=false,float LookPitch=0);

public sealed class WorldCameraControls
{
    private float _yaw;
    private float _pitch;
    public bool FirstPerson {get;private set;}
    public float LookPitch {get;private set;}
    public const float MouseSensitivity=.003f;
    public void TogglePerspective()=>FirstPerson=!FirstPerson;

    public void LookVertical(float pixels)
    {
        if(!float.IsFinite(pixels))throw new ArgumentOutOfRangeException(nameof(pixels));
        LookPitch=Math.Clamp(LookPitch-pixels*MouseSensitivity,-1.25f,1.25f);
    }

    public float FieldOfView {get;private set;}=75;

    public void Adjust(int yaw,int pitch,int zoom,float seconds)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        _yaw=MathF.IEEERemainder(_yaw+yaw*seconds*1.5f,MathF.Tau);
        _pitch=Math.Clamp(_pitch+pitch*seconds*1.5f,-1.2f,1.2f);
        FieldOfView=Math.Clamp(FieldOfView-zoom*seconds*45,30,100);
    }

    public void ZoomStep(int direction)
    {
        if(direction is not (1 or -1))throw new ArgumentOutOfRangeException(nameof(direction));
        FieldOfView=Math.Clamp(FieldOfView-direction*5,30,100);
    }

    public WorldCameraState Capture()=>new(_yaw,_pitch,FieldOfView,FirstPerson,LookPitch);

    public void Restore(WorldCameraState state)
    {
        if(!float.IsFinite(state.Yaw)||!float.IsFinite(state.Pitch)||!float.IsFinite(state.FieldOfView)||!float.IsFinite(state.LookPitch))
            throw new ArgumentException("Nonfinite camera state.",nameof(state));
        _yaw=MathF.IEEERemainder(state.Yaw,MathF.Tau);
        _pitch=Math.Clamp(state.Pitch,-1.2f,1.2f);
        FieldOfView=Math.Clamp(state.FieldOfView,30,100);
        FirstPerson=state.FirstPerson;LookPitch=Math.Clamp(state.LookPitch,-1.25f,1.25f);
    }

    public void Reset()
    {
        _yaw=0;_pitch=0;FieldOfView=75;
    }

    public WorldCameraPose Apply(WorldCameraPose pose)
    {
        if (_yaw==0 && _pitch==0) return pose;
        var forward=(pose.Target-pose.Position).Normalized();
        var up=pose.Up.Normalized();
        // Use an orthonormal look frame; the baseline surface camera may look down.
        var right=forward.Cross(up).Normalized();
        if(right.LengthSquared()<.001f)return pose;
        var direction=forward.Rotated(up,_yaw);
        right=direction.Cross(up).Normalized();
        var baseElevation=MathF.Asin(Math.Clamp(direction.Dot(up),-1,1));
        var elevation=Math.Clamp(baseElevation+_pitch,-1.45f,1.45f);
        var planar=(direction-up*direction.Dot(up)).Normalized();
        var look=(planar*MathF.Cos(elevation)+up*MathF.Sin(elevation)).Normalized();
        return new(pose.Position,pose.Position+look*(pose.Target-pose.Position).Length(),up);
    }
}
