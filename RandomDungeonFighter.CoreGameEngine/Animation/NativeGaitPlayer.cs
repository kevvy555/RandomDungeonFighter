using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Session-owned physical gait: continuous phase, speed-blended
/// anatomical angles, exact per-leg stance flags. No physical displacement
/// is generated here; terrain foot locking is a separate IK stage.</summary>
public sealed class NativeGaitPlayer(CreatureRigLayout layout,WalkTuning tuning)
{
    private float _phase,_weight,_run;
    private Vector2 _direction=Vector2.UnitY;
    public float Phase=>_phase;
    public float Weight=>_weight;
    public GroundContactInfo GroundContact {get;private set;}=GroundContactInfo.FullyAirborne;
    public NativeCreaturePose Step(CreatureMotionFrame frame)
    {
        if(!float.IsFinite(frame.Seconds)||frame.Seconds<0)throw new ArgumentOutOfRangeException(nameof(frame));
        var speed=float.IsFinite(frame.SpeedTilesPerSecond)?Math.Max(0,frame.SpeedTilesPerSecond):0;
        var supported=frame.Grounded&&!frame.JumpProgress.HasValue;
        var target=supported&&speed>.025f?1f:0f;
        var blend=Math.Clamp(frame.Seconds*8,0,1);
        _weight+=Math.Clamp(target-_weight,-blend,blend);
        _run+=Math.Clamp((frame.Running?1f:0f)-_run,-blend,blend);
        if(supported&&speed>.025f)
            _phase=Wrap(_phase+frame.Seconds*Math.Clamp(speed/tuning.ReferenceSpeed,.15f,5f));
        if(frame.LocalTravel is { } intent&&float.IsFinite(intent.LengthSquared())&&intent.LengthSquared()>.00001f)
        {
            var next=Vector2.Lerp(_direction,Vector2.Normalize(intent),blend);
            if(next.LengthSquared()>.00001f)_direction=next;
            else _direction=Vector2.Normalize(intent);
        }
        var pose=new NativeCreaturePose();
        var contacts=new Dictionary<int,LegPlantState>();
        var detached=layout.GetDetachedPartIds();
        var stride=.34f+.26f*_run;
        var stance=.60f-.10f*_run;
        var sway=MathF.Sin(2*MathF.PI*_phase)*_weight;
        foreach(var part in layout.Parts)
        {
            var side=part.PoseIndex;
            var type=part.Part.PartType;
            var p=Wrap(_phase+(side%2)*.5f+(side/2)/12f);
            var lift=p<stance?0:MathF.Sin(MathF.PI*(p-stance)/(1-stance));
            var sweep=MathF.Cos(2*MathF.PI*p)*stride*_weight;
            var flex=lift*(.65f+.45f*_run)*_weight;
            var lateral=_direction.X*(side%2==0?1:-1);
            var angle=type switch
            {
                BodyPartType.UpperLeg=>new NativeJointAngles(sweep*_direction.Y,.035f+sweep*lateral),
                BodyPartType.LowerLeg=>new NativeJointAngles(flex),
                BodyPartType.Foot=>new NativeJointAngles(Math.Clamp(-sweep*_direction.Y+flex,-.6f,.7f)),
                BodyPartType.UpperArm=>new NativeJointAngles(-sweep*_direction.Y*.8f,.08f-sweep*lateral*.6f),
                BodyPartType.LowerArm=>new NativeJointAngles(.12f+(.14f+Math.Max(0,-sweep)*.55f)*_weight),
                BodyPartType.Hand=>new NativeJointAngles(.06f),
                BodyPartType.Torso=>new NativeJointAngles(.06f*_run*_weight,.025f*sway,.08f*sway),
                BodyPartType.Head=>new NativeJointAngles(-.04f*_run*_weight,-.015f*sway,-.05f*sway),
                BodyPartType.Tail=>new NativeJointAngles(0,0,.18f*sway),
                BodyPartType.Wing=>new NativeJointAngles(0,.10f*sway),
                _=>default
            };
            pose.Set(type,side,angle);
            if(type==BodyPartType.UpperLeg)
                contacts[side]=!supported||detached.Contains(part.Part.ComponentId)?LegPlantState.Airborne:
                    _weight<.02f||p<stance?LegPlantState.Planted:LegPlantState.Lifted;
        }
        // Keep the entire body rigid; support alignment may further adjust
        // height from the lowest planted foot. Never scale a limb for bob.
        pose.RootTranslation=new Vector3(sway*layout.BoundsSize.X*.025f,
            -MathF.Cos(4*MathF.PI*_phase)*Math.Min(.04f,tuning.BobAmplitude)*layout.BoundsSize.Y*_weight,0);
        GroundContact=supported?new GroundContactInfo(contacts):GroundContactInfo.FullyAirborne;
        return pose;
    }

    private static float Wrap(float phase)=>phase-MathF.Floor(phase);
}
