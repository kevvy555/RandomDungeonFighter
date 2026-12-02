using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Visual poses driven by authoritative physical state and velocity.
/// The only clocks are blend/recovery and distance-based climbing cadence.
/// No animation changes position, gravity, input acceptance or combat timing.</summary>
public sealed class NativeVerticalPosePlayer(IReadOnlyList<RigPart> parts)
{
    private const float LandingDuration=.18f;
    private PhysicalGroundState _previous=PhysicalGroundState.Unavailable;
    private float _previousSpeed,_landingRemaining,_landingStrength,_climbPhase;
    private float _verticalBlend;
    private readonly Dictionary<(BodyPartType,int),NativeJointAngles> _prior=new();
    public bool LandedThisFrame {get;private set;}
    public float LandingWeight=>_landingRemaining/LandingDuration;
    public float ClimbPhase=>_climbPhase;

    public void Apply(NativeCreaturePose pose,CreatureMotionFrame frame)
    {
        if(!float.IsFinite(frame.Seconds)||frame.Seconds<0)throw new ArgumentOutOfRangeException(nameof(frame));
        var state=frame.MotionState;
        if(state==PhysicalGroundState.Unavailable)
            state=frame.JumpProgress.HasValue?PhysicalGroundState.Jumping:
                frame.Grounded?PhysicalGroundState.Grounded:PhysicalGroundState.Falling;
        var speed=float.IsFinite(frame.VerticalSpeed)?frame.VerticalSpeed:0;
        var grounded=state==PhysicalGroundState.Grounded&&frame.Grounded&&!frame.JumpProgress.HasValue;
        LandedThisFrame=grounded&&_previous is PhysicalGroundState.Jumping or PhysicalGroundState.Falling;
        if(LandedThisFrame)
        {
            _landingRemaining=LandingDuration;
            _landingStrength=Math.Clamp(Math.Max(.25f,-_previousSpeed/GroundGravity.TerminalFallSpeed),.25f,1);
        }
        else if(grounded)_landingRemaining=Math.Max(0,_landingRemaining-frame.Seconds);
        else _landingRemaining=0;
        if(state==PhysicalGroundState.Climbing)
        {
            // Cycle only for accepted travel, not for merely held climb input.
            _climbPhase+=Math.Clamp(speed,-30,30)*frame.Seconds*2;
            _climbPhase-=MathF.Floor(_climbPhase);
        }
        else if(_previous==PhysicalGroundState.Climbing)_climbPhase=0;

        var vertical=!grounded;
        var blend=Math.Clamp(frame.Seconds*14,0,1);
        if(_previous==PhysicalGroundState.Unavailable)blend=1;
        _verticalBlend=vertical?Math.Min(1,_verticalBlend+blend):Math.Max(0,_verticalBlend-blend);
        var compression=_landingStrength*LandingWeight;
        foreach(var part in parts)
        {
            var type=part.Part.PartType;var side=part.PoseIndex;
            var key=(type,side);
            pose.TryGet(type,side,out var gait);
            var target=vertical?VerticalAngles(type,side,state,speed,frame.JumpProgress):
                LandingAngles(type,gait,compression);
            // Smooth state transition from prior actual native angle, but
            // preserve steady gait exactly when neither state is vertical.
            var result=(_verticalBlend>0||vertical)&&_prior.TryGetValue(key,out var old)
                ?NativeJointAngles.Blend(old,target,blend):target;
            pose.Set(type,side,result);_prior[key]=result;
        }
        if(vertical)pose.RootTranslation=Vector3.Zero;
        _previous=state;_previousSpeed=speed;
    }

    private NativeJointAngles VerticalAngles(BodyPartType type,int side,PhysicalGroundState state,float speed,float? jumpProgress)
    {
        var falling=Math.Clamp(-speed/GroundGravity.TerminalFallSpeed,0,1);
        var rising=Math.Clamp(speed/GroundGravity.JumpLaunchSpeed,0,1);
        var tuck=state==PhysicalGroundState.Jumping
            ?MathF.Sin(Math.Clamp(jumpProgress??.5f,0,1)*MathF.PI):0;
        if(state==PhysicalGroundState.Climbing)
        {
            var phase=MathF.Sin(2*MathF.PI*_climbPhase+(side%2)*MathF.PI+(side/2)*.5f);
            return type switch
            {
                BodyPartType.UpperArm=>new(2.15f+.45f*phase,.22f),
                BodyPartType.LowerArm=>new(.85f-.4f*phase),
                BodyPartType.Hand=>new(.15f),
                BodyPartType.Finger=>new(.75f),
                BodyPartType.UpperLeg=>new(.55f-.3f*phase,.13f),
                BodyPartType.LowerLeg=>new(.85f-.4f*phase),
                BodyPartType.Foot=>new(.18f),
                BodyPartType.Head=>new(speed>=0?.22f:-.15f),
                _=>default
            };
        }
        if(state is PhysicalGroundState.Space or PhysicalGroundState.SurfaceThrust)
            return type switch
            {
                BodyPartType.UpperArm=>new(.28f,.34f),
                BodyPartType.LowerArm=>new(.45f),
                BodyPartType.UpperLeg=>new(.14f,.1f),
                BodyPartType.LowerLeg=>new(.25f),
                _=>default
            };
        return type switch
        {
            BodyPartType.UpperLeg=>new(.12f+.38f*tuck+.13f*falling,.10f),
            BodyPartType.LowerLeg=>new(.18f+.72f*tuck+.14f*falling),
            BodyPartType.Foot=>new(.1f+.18f*tuck),
            BodyPartType.UpperArm=>new(.32f+.65f*rising+.28f*tuck,.25f+.55f*falling),
            BodyPartType.LowerArm=>new(.28f+.44f*tuck),
            BodyPartType.Torso=>new(.08f+.10f*falling),
            BodyPartType.Head=>new(.05f-.12f*falling),
            _=>default
        };
    }

    private static NativeJointAngles LandingAngles(BodyPartType type,NativeJointAngles gait,float compression)
        =>type switch
        {
            BodyPartType.UpperLeg=>gait with {Flexion=gait.Flexion+.40f*compression},
            BodyPartType.LowerLeg=>gait with {Flexion=gait.Flexion+.75f*compression},
            BodyPartType.Foot=>gait with {Flexion=gait.Flexion+.35f*compression},
            BodyPartType.Torso=>gait with {Flexion=gait.Flexion+.12f*compression},
            BodyPartType.UpperArm=>gait with {Flexion=gait.Flexion+.22f*compression},
            _=>gait
        };
}
