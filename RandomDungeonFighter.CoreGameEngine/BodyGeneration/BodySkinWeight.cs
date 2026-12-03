using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct BoneInfluence(BodyBoneId Bone,float Weight)
{
    // Preserve the typed humanoid API while allowing structural bone ordinals.
    public int BoneIndex=>(int)Bone;
    public BoneInfluence(int boneIndex,float weight):this((BodyBoneId)boneIndex,weight)
    {
        if(boneIndex<0)throw new ArgumentOutOfRangeException(nameof(boneIndex));
    }
}

/// <summary>Normalized deterministic four-influence skin assignment, matching
/// the native mesh upload limit. Zero-weight slots are padded by the adapter.</summary>
public sealed class BodySkinWeight
{
    public IReadOnlyList<BoneInfluence> Influences {get;}
    private BodySkinWeight(IEnumerable<BoneInfluence> values)
    {
        var combined=values.GroupBy(v=>v.Bone)
            .Select(g=>new BoneInfluence(g.Key,g.Sum(v=>v.Weight)))
            .Where(v=>v.Weight>1e-7f)
            .OrderByDescending(v=>v.Weight).ThenBy(v=>v.Bone).Take(4).ToArray();
        var sum=combined.Sum(v=>v.Weight);
        if(!float.IsFinite(sum)||sum<=0)throw new ArgumentException("Invalid skin weights.");
        Influences=Array.AsReadOnly(combined.Select(v=>v with {Weight=v.Weight/sum}).ToArray());
    }

    public static BodySkinWeight Rigid(BodyBoneId bone)=>Rigid((int)bone);
    public static BodySkinWeight Rigid(int boneIndex)=>new([new BoneInfluence(boneIndex,1)]);

    public static BodySkinWeight Blend(BodySkinWeight a,BodySkinWeight b,float t)
    {
        if(!float.IsFinite(t)||t<0||t>1)throw new ArgumentOutOfRangeException(nameof(t));
        if(t==0)return a;if(t==1)return b;
        return new(a.Influences.Select(v=>v with {Weight=v.Weight*(1-t)})
            .Concat(b.Influences.Select(v=>v with {Weight=v.Weight*t})));
    }

    public Vector3 Position(Vector3 position,IReadOnlyList<Matrix4x4> skin)
    {
        var result=Vector3.Zero;
        foreach(var v in Influences)result+=Vector3.Transform(position,skin[v.BoneIndex])*v.Weight;
        return result;
    }

    public Vector3 Normal(Vector3 normal,IReadOnlyList<Matrix4x4> skin)
    {
        var result=Vector3.Zero;
        foreach(var v in Influences)result+=Vector3.TransformNormal(normal,skin[v.BoneIndex])*v.Weight;
        return result.LengthSquared()>1e-12f?Vector3.Normalize(result):normal;
    }
}
