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
    public IndexedBodySkeleton Indexed {get;}
    private UpperBodySkeleton(BodyBone[] bones)
    {
        Indexed=new IndexedBodySkeleton(bones.Select(b=>new IndexedBodyBone(
            (int)b.Id,b.Parent is { } p?(int)p:null,b.Pivot,b.Id.ToString())));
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

    public Vector3 LocalRest(BodyBoneId id)=>Indexed.LocalRest((int)id);

    /// <summary>Typed humanoid adapter to the common indexed CPU skin matrices.</summary>
    public Matrix4x4[] SkinMatrices(IReadOnlyDictionary<BodyBoneId,Quaternion> rotations)
    {
        ArgumentNullException.ThrowIfNull(rotations);
        return Indexed.SkinMatrices(rotations.ToDictionary(r=>(int)r.Key,r=>r.Value));
    }
}
