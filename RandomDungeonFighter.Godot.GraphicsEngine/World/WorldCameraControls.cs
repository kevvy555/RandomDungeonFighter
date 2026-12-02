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
    public bool Cinematic {get;private set;}
    private float _orbitYaw;
    private float _orbitElevation=.3f;
    public float OrbitDistance {get;private set;}=1.5f;
    public void TogglePerspective()
    {
        Cinematic=false;
        FirstPerson=!FirstPerson;
    }

    public void ToggleCinematic()
    {
        if(FirstPerson)return;
        Cinematic=!Cinematic;
        if(Cinematic)
        {
            _orbitYaw=0;
            _orbitElevation=.3f;
            OrbitDistance=1.5f;
        }
    }

    public void OrbitMouse(float horizontalPixels,float verticalPixels)
    {
        if(!float.IsFinite(horizontalPixels)||!float.IsFinite(verticalPixels))
            throw new ArgumentOutOfRangeException(nameof(horizontalPixels));
        if(!Cinematic)return;
        _orbitYaw=MathF.IEEERemainder(_orbitYaw-horizontalPixels*MouseSensitivity,MathF.Tau);
        _orbitElevation=Math.Clamp(_orbitElevation+verticalPixels*MouseSensitivity,0,1.4f);
    }

    public WorldCameraPose Orbit(WorldCameraPose actor,float unitsPerTile)
    {
        if(!float.IsFinite(unitsPerTile)||unitsPerTile<=0)
            throw new ArgumentOutOfRangeException(nameof(unitsPerTile));
        var up=actor.Up.Normalized();
        var forward=(actor.Target-actor.Position).Normalized();
        var behind=(-forward).Rotated(up,_orbitYaw);
        var offset=(behind*MathF.Cos(_orbitElevation)+up*MathF.Sin(_orbitElevation))*OrbitDistance*unitsPerTile;
        return new(actor.Position+offset,actor.Position,up);
    }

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
        if(Cinematic)
        {
            OrbitDistance=Math.Clamp(OrbitDistance*(direction==1?.8f:1.25f),.22f,8f);
            return;
        }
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
        Cinematic=false;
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
