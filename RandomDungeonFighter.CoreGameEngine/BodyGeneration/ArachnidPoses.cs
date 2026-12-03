using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum ArachnidMotion { Standing,Walking,Attack }
public readonly record struct ArachnidJointPose(float Swing=0,float Lift=0,float Flex=0,float Fang=0)
{
    public void Validate()
    {
        if(new[]{Swing,Lift,Flex,Fang}.Any(v=>!float.IsFinite(v)||MathF.Abs(v)>45))
            throw new ArgumentOutOfRangeException(nameof(ArachnidJointPose));
    }
}

public static class ArachnidPoses
{
    public static IReadOnlyDictionary<int,Quaternion> Rotations(ArachnidGeometry spider,ArachnidMotion motion,
        float seconds,ArachnidJointPose left=default,ArachnidJointPose right=default)
    {
        if(!float.IsFinite(seconds)||!Enum.IsDefined(motion))throw new ArgumentOutOfRangeException(nameof(seconds));
        left.Validate();right.Validate();
        var rotations=new Dictionary<int,Quaternion>();
        foreach(var chain in spider.Chains)
        {
            var p=chain.Side>0?left:right;
            if(chain.Pair<0)
            {
                var attack=motion==ArachnidMotion.Attack?20:0;
                rotations[chain.Bones[0]]=Axis(Vector3.UnitY,chain.Side*Math.Clamp(p.Fang+attack,-45,45));
                continue;
            }
            var phase=seconds*MathF.Tau*1.1f+((chain.Pair+(chain.Side<0?1:0))%2)*MathF.PI;
            var swing=motion==ArachnidMotion.Walking?MathF.Sin(phase)*14:0;
            var lift=motion==ArachnidMotion.Walking?MathF.Max(0,MathF.Cos(phase))*18:
                motion==ArachnidMotion.Attack&&chain.Pair==spider.Topology.LegPairs-1?28:0;
            var radial=spider.Geometry.Skeleton.Bones[chain.Bones[2]].Pivot-
                spider.Geometry.Skeleton.Bones[chain.Bones[0]].Pivot;
            radial.Y=0;radial=Vector3.Normalize(radial);
            var bend=Vector3.Normalize(Vector3.Cross(radial,Vector3.UnitY));
            rotations[chain.Bones[0]]=Axis(Vector3.UnitY,chain.Side*Math.Clamp(p.Swing+swing,-45,45));
            rotations[chain.Bones[1]]=Axis(bend,Math.Clamp(p.Lift+lift,-45,45));
            rotations[chain.Bones[4]]=Axis(bend,Math.Clamp(p.Flex-lift*.65f,-45,45));
        }
        return rotations;
    }

    private static Quaternion Axis(Vector3 axis,float degrees)=>Quaternion.CreateFromAxisAngle(axis,degrees*MathF.PI/180);
}
