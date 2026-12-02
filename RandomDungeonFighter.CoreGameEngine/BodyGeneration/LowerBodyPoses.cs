using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct LegPoseParameters(float HipFlexion=0,float HipAbduction=0,float HipTwist=0,
    float KneeFlexion=0,float AnkleFlexion=0,float AnkleRoll=0)
{
    public void Validate()
    {
        ArmPoseParameters.Limit(HipFlexion,-45,115);ArmPoseParameters.Limit(HipAbduction,-20,50);
        ArmPoseParameters.Limit(HipTwist,-45,45);ArmPoseParameters.Limit(KneeFlexion,0,138);
        ArmPoseParameters.Limit(AnkleFlexion,-40,40);ArmPoseParameters.Limit(AnkleRoll,-20,20);
    }
}

public enum LowerBodyMotion { Standing,Walking,Running,Crouching }

/// <summary>Isolated preview poses, not the game's gait or IK solver.</summary>
public static class LowerBodyPoses
{
    public static UpperBodyPose Sample(LowerBodyMotion motion,float seconds)
    {
        if(!float.IsFinite(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
        if(motion==LowerBodyMotion.Standing)return UpperBodyPose.Neutral;
        if(motion==LowerBodyMotion.Crouching)return UpperBodyPose.Neutral with
        {
            SpineBend=20,LeftLeg=new(HipFlexion:65,KneeFlexion:105,AnkleFlexion:35),
            RightLeg=new(HipFlexion:65,KneeFlexion:105,AnkleFlexion:35)
        };
        if(motion is not (LowerBodyMotion.Walking or LowerBodyMotion.Running))throw new ArgumentOutOfRangeException(nameof(motion));
        var run=motion==LowerBodyMotion.Running;
        var phase=seconds*MathF.Tau*(run?1.8f:1.0f);
        LegPoseParameters Leg(float a)
        {
            var swing=MathF.Sin(a);
            return new(HipFlexion:swing*(run?43:25),KneeFlexion:10+MathF.Max(0,MathF.Cos(a))*(run?100:55),
                AnkleFlexion:10*swing);
        }
        return UpperBodyPose.Neutral with
        {
            LeftLeg=Leg(phase),RightLeg=Leg(phase+MathF.PI),
            Left=new(ShoulderForward:-MathF.Sin(phase)*(run?35:18),ElbowBend:run?75:12),
            Right=new(ShoulderForward:MathF.Sin(phase)*(run?35:18),ElbowBend:run?75:12),
            SpineBend=run?10:2
        };
    }

    internal static void AddRotations(Dictionary<BodyBoneId,Quaternion> result,LegPoseParameters pose,int side,
        BodyBoneId femur,BodyBoneId tibia,BodyBoneId foot)
    {
        pose.Validate();
        static Quaternion Axis(Vector3 axis,float degrees)=>Quaternion.CreateFromAxisAngle(axis,degrees*MathF.PI/180);
        result[femur]=Quaternion.Concatenate(Quaternion.Concatenate(Axis(Vector3.UnitY,side*pose.HipTwist),
            Axis(Vector3.UnitX,-pose.HipFlexion)),Axis(Vector3.UnitZ,side*pose.HipAbduction));
        result[tibia]=Axis(Vector3.UnitX,pose.KneeFlexion);
        result[foot]=Quaternion.Concatenate(Axis(Vector3.UnitX,-pose.AnkleFlexion),Axis(Vector3.UnitZ,side*pose.AnkleRoll));
    }
}
