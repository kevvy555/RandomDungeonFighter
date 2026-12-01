using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Native anatomical angles in radians. Positive flexion raises a
/// downward limb toward +Z for elbow/hip/shoulder, toward -Z for knee.
/// Positive abduction moves a limb away from the midline. Twist is local yaw.
/// The resulting Euler order is YXZ (row-vector Z,X,Y), matching Godot.</summary>
public readonly record struct NativeJointAngles(float Flexion,float Abduction=0,float Twist=0)
{
    public static NativeJointAngles Blend(NativeJointAngles a,NativeJointAngles b,float weight)
    {
        if(!float.IsFinite(weight))throw new ArgumentOutOfRangeException(nameof(weight));
        weight=Math.Clamp(weight,0,1);
        return new(a.Flexion+(b.Flexion-a.Flexion)*weight,
            a.Abduction+(b.Abduction-a.Abduction)*weight,a.Twist+(b.Twist-a.Twist)*weight);
    }
}

public sealed record NativeJointLimits(float MinFlexion,float MaxFlexion,float MaxAbduction=0,float MaxTwist=0)
{
    public JointPoseMapping Resolve(BodyPartType type,int side,NativeJointAngles angles)
    {
        if(!float.IsFinite(MinFlexion)||!float.IsFinite(MaxFlexion)||MinFlexion>MaxFlexion||
           !float.IsFinite(MaxAbduction)||MaxAbduction<0||!float.IsFinite(MaxTwist)||MaxTwist<0)
            throw new InvalidOperationException("Invalid native joint limits.");
        static float Safe(float v)=>float.IsFinite(v)?v:0;
        var flex=Math.Clamp(Safe(angles.Flexion),MinFlexion,MaxFlexion);
        var abduction=Math.Clamp(Safe(angles.Abduction),-MaxAbduction,MaxAbduction);
        var twist=Math.Clamp(Safe(angles.Twist),-MaxTwist,MaxTwist);
        var sign=side%2==0?1f:-1f;
        return new(new Vector3(type==BodyPartType.LowerLeg?flex:-flex,twist*sign,abduction*sign),Vector3.Zero);
    }

    public static NativeJointLimits For(BodyPartType type)=>type switch
    {
        BodyPartType.UpperArm=>new(-1.05f,2.8f,1.65f,1.5f),
        BodyPartType.LowerArm=>new(0,2.5f),
        BodyPartType.Hand=>new(-.9f,.9f,.45f,.65f),
        BodyPartType.UpperLeg=>new(-.85f,1.9f,.85f,.65f),
        BodyPartType.LowerLeg=>new(0,2.4f),
        BodyPartType.Foot=>new(-.65f,.8f,.25f,.25f),
        BodyPartType.Finger or BodyPartType.Toe=>new(0,1.4f),
        BodyPartType.Head=>new(-.7f,.7f,.45f,1.5f),
        BodyPartType.Torso=>new(-.45f,.45f,.35f,.65f),
        BodyPartType.Tail or BodyPartType.Wing or BodyPartType.Antenna=>new(-1.5f,1.5f,1.5f,1.5f),
        _=>new(0,0)
    };

    public static IReadOnlyDictionary<BodyPartType,NativeJointLimits> Overrides(SpeciesDefinition? species)
    {
        var result=new Dictionary<BodyPartType,NativeJointLimits>();
        void Add(IEnumerable<BodyPartSlotTemplate> slots)
        {
            foreach(var slot in slots)
            {
                if(slot.NativeLimits is { } limits)result[slot.PartType]=limits;
                if(slot.SubParts is { } children)Add(children);
            }
        }
        if(species is not null)Add(species.BodyPartSlots);
        return result;
    }
}

/// <summary>Physical-only pose keyed by stable component slots. Limb joints
/// may rotate but never translate. Root translation is in anatomy metres.</summary>
public sealed class NativeCreaturePose
{
    private readonly Dictionary<(BodyPartType,int),NativeJointAngles> _angles=new();
    public Vector3 RootTranslation {get;set;}
    public void Set(BodyPartType type,int side,NativeJointAngles angles)=>_angles[(type,side)]=angles;
    public bool TryGet(BodyPartType type,int side,out NativeJointAngles angles)=>_angles.TryGetValue((type,side),out angles);
    public void Remove(BodyPartType type,int side)=>_angles.Remove((type,side));

    public NativeCreaturePose Copy()
    {
        var result=new NativeCreaturePose{RootTranslation=RootTranslation};
        foreach(var (key,angles) in _angles)result._angles.Add(key,angles);
        return result;
    }
}
