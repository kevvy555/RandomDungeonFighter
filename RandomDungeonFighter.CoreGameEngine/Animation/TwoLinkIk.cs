using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Pure two-link IK in a common rig-local frame. Flexion is zero
/// at full extension and positive as the middle joint folds. The pole
/// specifies the desired direction of the middle joint away from the
/// root-to-target line, not a global orientation or translation.</summary>
public readonly record struct TwoLinkIkSolution(Vector3 Middle,Vector3 End,float Flexion,bool TargetClamped);

public static class TwoLinkIk
{
    public static TwoLinkIkSolution Solve(Vector3 root,Vector3 target,Vector3 bendPole,
        float firstLength,float secondLength,float minFlexion=0,float maxFlexion=2.4f)
    {
        if(!Finite(root)||!Finite(target)||!Finite(bendPole))
            throw new ArgumentOutOfRangeException(nameof(target),"IK inputs must be finite.");
        if(!float.IsFinite(firstLength)||!float.IsFinite(secondLength)||firstLength<=0||secondLength<=0)
            throw new ArgumentOutOfRangeException(nameof(firstLength),"Both links must have positive finite length.");
        if(!float.IsFinite(minFlexion)||!float.IsFinite(maxFlexion)||minFlexion<0||
           maxFlexion>MathF.PI||minFlexion>maxFlexion)
            throw new ArgumentOutOfRangeException(nameof(maxFlexion),"Flexion range must be within zero to pi.");

        // Use doubles for law-of-cosines intermediates and near-straight
        // cancellation; output remains in the existing float rig space.
        var a=(double)firstLength;var b=(double)secondLength;
        var minReach=Reach(a,b,maxFlexion);var maxReach=Reach(a,b,minFlexion);
        var delta=target-root;
        if(!Finite(delta))throw new ArgumentOutOfRangeException(nameof(target));
        var distance=(double)delta.Length();
        var direction=distance>1e-8?delta/(float)distance:-Vector3.UnitY;
        var length=Math.Clamp(distance,minReach,maxReach);
        var pole=Perpendicular(direction,bendPole);
        var end=root+direction*(float)length;
        var clamped=Math.Abs(length-distance)>1e-5*Math.Max(1,a+b);
        if(length<=1e-8*Math.Max(a,b))
        {
            // Equal links folded onto their own root: the pole defines the
            // otherwise ambiguous bend plane.
            return new(root+pole*firstLength,end,MathF.PI,clamped);
        }
        var along=(a*a-b*b+length*length)/(2*length);
        var height=Math.Sqrt(Math.Max(0,a*a-along*along));
        var middle=root+direction*(float)along+pole*(float)height;
        var cos=Math.Clamp((length*length-a*a-b*b)/(2*a*b),-1,1);
        return new(middle,end,(float)Math.Acos(cos),clamped);
    }

    private static double Reach(double a,double b,float flexion)
        =>Math.Sqrt(Math.Max(0,a*a+b*b+2*a*b*Math.Cos(flexion)));

    private static Vector3 Perpendicular(Vector3 direction,Vector3 pole)
    {
        var tangent=pole-direction*Vector3.Dot(pole,direction);
        if(tangent.LengthSquared()<1e-10f)
        {
            // Deterministic least-aligned cardinal fallback.
            var abs=Vector3.Abs(direction);
            var axis=abs.X<=abs.Y&&abs.X<=abs.Z?Vector3.UnitX:
                abs.Y<=abs.Z?Vector3.UnitY:Vector3.UnitZ;
            tangent=axis-direction*Vector3.Dot(axis,direction);
        }
        return Vector3.Normalize(tangent);
    }

    private static bool Finite(Vector3 v)=>float.IsFinite(v.LengthSquared());
}
