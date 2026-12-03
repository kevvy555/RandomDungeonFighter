using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct ArmPoseParameters(float ClavicleLift=0,float ShoulderLift=0,
    float ShoulderForward=0,float ShoulderTwist=0,float ElbowBend=0,float ForearmTwist=0,
    float WristBend=0,float WristSide=0)
{
    public void Validate()
    {
        Limit(ClavicleLift,-15,25);Limit(ShoulderLift,-25,150);
        Limit(ShoulderForward,-40,100);Limit(ShoulderTwist,-90,90);
        Limit(ElbowBend,0,145);Limit(ForearmTwist,-85,85);
        Limit(WristBend,-60,60);Limit(WristSide,-25,25);
    }

    internal static void Limit(float angle,float min,float max)
    {
        if(!float.IsFinite(angle)||angle<min||angle>max)
            throw new ArgumentOutOfRangeException(nameof(angle));
    }
}

public enum UpperBodyPosePreset { Neutral,TPose,Flex,Reach }

/// <summary>POC joint parameters in degrees, with approximate anatomical limits.
/// Digit articulation is intentionally absent.</summary>
public sealed record UpperBodyPose(float SpineBend,float SpineTwist,float NeckTurn,float NeckTilt,
    ArmPoseParameters Left,ArmPoseParameters Right)
{
    public LegPoseParameters LeftLeg {get;init;}
    public LegPoseParameters RightLeg {get;init;}
    public static UpperBodyPose Neutral=>new(0,0,0,0,default,default);

    public static UpperBodyPose Preset(UpperBodyPosePreset preset)=>preset switch
    {
        UpperBodyPosePreset.Neutral=>Neutral,
        UpperBodyPosePreset.TPose=>Neutral with {Left=new(ShoulderLift:62.6f),Right=new(ShoulderLift:62.6f)},
        UpperBodyPosePreset.Flex=>Neutral with {Left=new(ShoulderLift:62,ElbowBend:120,ForearmTwist:35),
            Right=new(ShoulderLift:62,ElbowBend:120,ForearmTwist:35)},
        UpperBodyPosePreset.Reach=>Neutral with {SpineBend=8,Left=new(ShoulderLift:130,ElbowBend:15),
            Right=new(ShoulderLift:130,ElbowBend:15)},
        _=>throw new ArgumentOutOfRangeException(nameof(preset))
    };

    public IReadOnlyDictionary<BodyBoneId,Quaternion> Rotations(UpperBodySkeleton skeleton)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        return RotationsCore(skeleton.Indexed);
    }

    public IReadOnlyDictionary<int,Quaternion> IndexedRotations(IndexedBodySkeleton skeleton)
        =>RotationsCore(skeleton).ToDictionary(r=>(int)r.Key,r=>r.Value);

    private IReadOnlyDictionary<BodyBoneId,Quaternion> RotationsCore(IndexedBodySkeleton skeleton)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArmPoseParameters.Limit(SpineBend,-30,40);ArmPoseParameters.Limit(SpineTwist,-40,40);
        ArmPoseParameters.Limit(NeckTurn,-65,65);ArmPoseParameters.Limit(NeckTilt,-35,35);
        Left.Validate();Right.Validate();
        var result=new Dictionary<BodyBoneId,Quaternion>
        {
            [BodyBoneId.Lumbar]=Combined(Axis(Vector3.UnitX,SpineBend*.45f),Axis(Vector3.UnitY,SpineTwist*.35f)),
            [BodyBoneId.Thoracic]=Combined(Axis(Vector3.UnitX,SpineBend*.35f),Axis(Vector3.UnitY,SpineTwist*.40f)),
            [BodyBoneId.Chest]=Combined(Axis(Vector3.UnitX,SpineBend*.20f),Axis(Vector3.UnitY,SpineTwist*.25f)),
            [BodyBoneId.Neck]=Combined(Axis(Vector3.UnitY,NeckTurn*.6f),Axis(Vector3.UnitZ,NeckTilt*.6f)),
            [BodyBoneId.Head]=Combined(Axis(Vector3.UnitY,NeckTurn*.4f),Axis(Vector3.UnitZ,NeckTilt*.4f))
        };
        AddArm(Left,1,BodyBoneId.LeftClavicle,BodyBoneId.LeftUpperArm,BodyBoneId.LeftForearm,
            BodyBoneId.LeftForearmTwist,BodyBoneId.LeftHand);
        AddArm(Right,-1,BodyBoneId.RightClavicle,BodyBoneId.RightUpperArm,BodyBoneId.RightForearm,
            BodyBoneId.RightForearmTwist,BodyBoneId.RightHand);
        if(skeleton.Bones.Count>(int)BodyBoneId.RightFoot)
        {
            LowerBodyPoses.AddRotations(result,LeftLeg,1,BodyBoneId.LeftFemur,BodyBoneId.LeftTibia,BodyBoneId.LeftFoot);
            LowerBodyPoses.AddRotations(result,RightLeg,-1,BodyBoneId.RightFemur,BodyBoneId.RightTibia,BodyBoneId.RightFoot);
        }
        return result;

        void AddArm(ArmPoseParameters pose,int side,BodyBoneId clavicle,BodyBoneId upper,
            BodyBoneId forearm,BodyBoneId twist,BodyBoneId hand)
        {
            var axis=Vector3.Normalize(skeleton.Bones[(int)forearm].Pivot-skeleton.Bones[(int)upper].Pivot);
            var bend=Vector3.Normalize(Vector3.Cross(axis,Vector3.UnitZ));
            result[clavicle]=Axis(Vector3.UnitZ,side*pose.ClavicleLift);
            result[upper]=Combined(Axis(axis,side*pose.ShoulderTwist),Axis(bend,pose.ShoulderForward),
                Axis(Vector3.UnitZ,side*pose.ShoulderLift));
            result[forearm]=Axis(bend,pose.ElbowBend);
            result[twist]=Axis(axis,side*pose.ForearmTwist);
            result[hand]=Combined(Axis(bend,pose.WristBend),Axis(Vector3.UnitZ,side*pose.WristSide));
        }
    }

    private static Quaternion Axis(Vector3 axis,float degrees)
        =>Quaternion.CreateFromAxisAngle(axis,degrees*MathF.PI/180);

    private static Quaternion Combined(params Quaternion[] rotations)
        =>rotations.Aggregate(Quaternion.Identity,Quaternion.Concatenate);
}
