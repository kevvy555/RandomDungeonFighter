using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum BodyBoneId
{
    Root,Lumbar,Thoracic,Chest,Neck,Head,
    LeftClavicle,LeftUpperArm,LeftForearm,LeftForearmTwist,LeftHand,
    RightClavicle,RightUpperArm,RightForearm,RightForearmTwist,RightHand,
    Pelvis,LeftFemur,LeftTibia,LeftFibula,LeftFoot,RightFemur,RightTibia,RightFibula,RightFoot
}

public sealed record BodyBone(BodyBoneId Id,BodyBoneId? Parent,Vector3 Pivot);

/// <summary>Rest-space pivots in metres, parent-before-child order. All rest
/// rotations are identity; native bindings derive parent-relative translations.</summary>
public sealed class UpperBodySkeleton
{
    public IReadOnlyList<BodyBone> Bones {get;}
    private UpperBodySkeleton(BodyBone[] bones)
    {
        for(var i=0;i<bones.Length;i++)
        {
            var b=bones[i];
            if((int)b.Id!=i||!MorphMesh.Finite(b.Pivot)||b.Parent is { } p&&(int)p>=i)
                throw new ArgumentException("Invalid anatomical skeleton.");
        }
        Bones=Array.AsReadOnly(bones);
    }

    public static UpperBodySkeleton Create(NeckMesh neck,ArmMesh left,ArmMesh right,IEnumerable<BodyBone>? additional=null)
    {
        var height=neck.Base.Y;
        var bones=new List<BodyBone>
        {
            new(BodyBoneId.Root,null,Vector3.Zero),
            new(BodyBoneId.Lumbar,BodyBoneId.Root,new(0,height*.25f,0)),
            new(BodyBoneId.Thoracic,BodyBoneId.Lumbar,new(0,height*.52f,0)),
            new(BodyBoneId.Chest,BodyBoneId.Thoracic,new(0,height*.73f,0)),
            new(BodyBoneId.Neck,BodyBoneId.Chest,neck.Base),
            new(BodyBoneId.Head,BodyBoneId.Neck,neck.Top)
        };
        AddArm(left,BodyBoneId.LeftClavicle,BodyBoneId.LeftUpperArm,BodyBoneId.LeftForearm,BodyBoneId.LeftForearmTwist,BodyBoneId.LeftHand);
        AddArm(right,BodyBoneId.RightClavicle,BodyBoneId.RightUpperArm,BodyBoneId.RightForearm,BodyBoneId.RightForearmTwist,BodyBoneId.RightHand);
        if(additional is not null)bones.AddRange(additional);
        return new UpperBodySkeleton(bones.ToArray());

        void AddArm(ArmMesh arm,BodyBoneId clavicle,BodyBoneId upper,BodyBoneId lower,BodyBoneId twist,BodyBoneId hand)
        {
            var chest=bones[(int)BodyBoneId.Chest].Pivot;
            bones.Add(new(clavicle,BodyBoneId.Chest,Vector3.Lerp(chest,arm.Shoulder,.25f)));
            bones.Add(new(upper,clavicle,arm.Shoulder));
            bones.Add(new(lower,upper,arm.Elbow));
            bones.Add(new(twist,lower,Vector3.Lerp(arm.Elbow,arm.Wrist,.5f)));
            bones.Add(new(hand,twist,arm.Wrist));
        }
    }

    public Vector3 LocalRest(BodyBoneId id)
    {
        var b=Bones[(int)id];
        return b.Pivot-(b.Parent is { } parent?Bones[(int)parent].Pivot:Vector3.Zero);
    }

    /// <summary>Reference CPU skin matrices for tests and posed hair attachment.
    /// System.Numerics row-vector convention; native rig uses equivalent rests.</summary>
    public Matrix4x4[] SkinMatrices(IReadOnlyDictionary<BodyBoneId,Quaternion> rotations)
    {
        ArgumentNullException.ThrowIfNull(rotations);
        foreach(var (id,q) in rotations)
            if((int)id<0||(int)id>=Bones.Count||!float.IsFinite(q.LengthSquared())||q.LengthSquared()<1e-12f)
                throw new ArgumentException("Invalid pose rotation.");
        var globals=new Matrix4x4[Bones.Count];var result=new Matrix4x4[Bones.Count];
        foreach(var b in Bones)
        {
            var i=(int)b.Id;
            var q=Quaternion.Normalize(rotations.GetValueOrDefault(b.Id,Quaternion.Identity));
            var local=Matrix4x4.CreateFromQuaternion(q)*Matrix4x4.CreateTranslation(LocalRest(b.Id));
            globals[i]=b.Parent is { } parent?local*globals[(int)parent]:local;
            result[i]=Matrix4x4.CreateTranslation(-b.Pivot)*globals[i];
        }
        return result;
    }
}
