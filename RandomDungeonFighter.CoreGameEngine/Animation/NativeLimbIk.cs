using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Convert geometric two-link solutions into the same bounded
/// anatomical rotations consumed by Core FK and Godot. No limb translation.</summary>
public static class NativeLimbIk
{
    public static Matrix4x4 Rotation(Vector3 r)=>Matrix4x4.CreateRotationZ(r.Z)*
        Matrix4x4.CreateRotationX(r.X)*Matrix4x4.CreateRotationY(r.Y);

    public static NativeJointAngles Angles(BodyPartType type,int side,Matrix4x4 rotation)
    {
        var x=MathF.Asin(Math.Clamp(-rotation.M32,-1,1));
        var y=MathF.Atan2(rotation.M31,rotation.M33);
        var z=MathF.Atan2(rotation.M12,rotation.M22);
        if(Math.Abs(MathF.Cos(x))<.0001f)
        {
            y=MathF.Atan2(-rotation.M13,rotation.M11);z=0;
        }
        var sign=side%2==0?1f:-1f;
        return new(type==BodyPartType.LowerLeg?x:-x,z*sign,y*sign);
    }

    public static bool TrySolve(Vector3 target,Vector3 pole,float firstLength,float secondLength,
        BodyPartType upperType,int side,NativeJointLimits upperLimits,NativeJointLimits lowerLimits,
        out NativeJointAngles upper,out NativeJointAngles lower)
    {
        upper=lower=default;
        if(upperType is not (BodyPartType.UpperLeg or BodyPartType.UpperArm))
            throw new ArgumentOutOfRangeException(nameof(upperType));
        var leg=upperType==BodyPartType.UpperLeg;
        var lowerType=leg?BodyPartType.LowerLeg:BodyPartType.LowerArm;
        var solution=TwoLinkIk.Solve(Vector3.Zero,target,pole,firstLength,secondLength,
            lowerLimits.MinFlexion,lowerLimits.MaxFlexion);
        if(solution.TargetClamped)return false;
        var first=Vector3.Normalize(solution.Middle);
        var second=Vector3.Normalize(solution.End-solution.Middle);
        var tangent=second-first*Vector3.Dot(first,second);
        if(tangent.LengthSquared()<1e-8f)
        {
            tangent=-(pole-first*Vector3.Dot(first,pole));
            if(tangent.LengthSquared()<1e-8f)return false;
        }
        var y=-first;
        var z=Vector3.Normalize(tangent)*(leg?-1:1);
        var x=Vector3.Normalize(Vector3.Cross(y,z));
        z=Vector3.Cross(x,y);
        var matrix=new Matrix4x4(x.X,x.Y,x.Z,0,y.X,y.Y,y.Z,0,z.X,z.Y,z.Z,0,0,0,0,1);
        upper=Angles(upperType,side,matrix);
        lower=new(solution.Flexion);
        var upperRotation=Rotation(upperLimits.Resolve(upperType,side,upper).Rotation);
        var lowerRotation=Rotation(lowerLimits.Resolve(lowerType,side,lower).Rotation);
        var achieved=Vector3.TransformNormal(-Vector3.UnitY*firstLength,upperRotation)+
            Vector3.TransformNormal(-Vector3.UnitY*secondLength,lowerRotation*upperRotation);
        // A geometrically reachable target may violate shoulder/hip limits.
        // Reject it instead of passing a clamped, inaccurate pose to the caller.
        return Vector3.Distance(achieved,target)<.002f;
    }
}
