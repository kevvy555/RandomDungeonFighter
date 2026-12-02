using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Fit the support hand to the real primary grip's root component.
/// Uses bounded two-link IK and actual hand offset, never moves the weapon
/// or changes equipment ownership. Unreachable targets leave the base pose.</summary>
public static class NativeSupportGrip
{
    public const float ToleranceMetres=.003f;

    public static bool Apply(PhysicalRigSnapshot snapshot,NativeCreaturePose pose,EquippedGripAssessment grip,
        ItemInstance weapon,SpeciesDefinition? species)
    {
        if(snapshot.IsDead||grip.Style is not (GripStyle.TwoHandLight or GripStyle.TwoHandHeavy)||
            grip.ParticipatingHandIds.Count!=2)return false;
        var byId=snapshot.Joints.Where(j=>j.Visible).ToDictionary(j=>j.Layout.Part.ComponentId);
        var primaryId=grip.ParticipatingHandIds.FirstOrDefault(id=>byId.TryGetValue(id,out var j)&&j.Layout.Part.HeldItemId==weapon.ItemId);
        if(primaryId.Value==Guid.Empty||!byId.TryGetValue(primaryId,out var primary))return false;
        var supportId=grip.ParticipatingHandIds.Single(id=>id!=primaryId);
        if(!byId.TryGetValue(supportId,out var support)||support.Layout.Part.PartType!=BodyPartType.Hand||
            support.Layout.Part.HeldItemId is { } held&&held!=weapon.ItemId)return false;
        if(support.Layout.ParentId is not { } lowerId||!byId.TryGetValue(lowerId,out var lower)||
            lower.Layout.Part.PartType!=BodyPartType.LowerArm||
            lower.Layout.ParentId is not { } upperId||!byId.TryGetValue(upperId,out var upper)||
            upper.Layout.Part.PartType!=BodyPartType.UpperArm||
            upper.Layout.ParentId is not { } parentId||!byId.TryGetValue(parentId,out var parent))return false;
        var limits=NativeJointLimits.Overrides(species);
        NativeJointLimits Limit(BodyPartType type)=>limits.GetValueOrDefault(type)??NativeJointLimits.For(type);
        var chain=new Chain(upper,lower,support,parent,Limit(BodyPartType.UpperArm),Limit(BodyPartType.LowerArm),Limit(BodyPartType.Hand));
        var targets=PhysicalGripGeometry.SupportTargets(weapon,primary,support.Layout)
            .OrderBy(p=>Vector3.DistanceSquared(p,PhysicalGripGeometry.PalmPoint(support)));
        foreach(var target in targets)
        {
            if(!TrySolve(chain,target,out var shoulder,out var elbow,out var wrist))continue;
            pose.Set(BodyPartType.UpperArm,upper.Layout.PoseIndex,shoulder);
            pose.Set(BodyPartType.LowerArm,lower.Layout.PoseIndex,elbow);
            pose.Set(BodyPartType.Hand,support.Layout.PoseIndex,wrist);
            return true;
        }
        return false;
    }

    private sealed record Chain(PhysicalRigJoint Upper,PhysicalRigJoint Lower,PhysicalRigJoint Hand,PhysicalRigJoint Parent,
        NativeJointLimits UpperLimit,NativeJointLimits LowerLimit,NativeJointLimits HandLimit);

    private static bool TrySolve(Chain chain,Vector3 target,out NativeJointAngles shoulder,out NativeJointAngles elbow,out NativeJointAngles wrist)
    {
        shoulder=elbow=wrist=default;
        if(!Matrix4x4.Invert(chain.Parent.JointTransform,out var inverse))return false;
        var localTarget=Vector3.Transform(target,inverse)-chain.Upper.Layout.Pivot;
        var side=chain.Upper.Layout.PoseIndex;
        var outward=Vector3.UnitX*(side%2==0?1:-1);
        var anchor=PhysicalGripGeometry.PalmAnchor(chain.Hand.Layout);
        // Keep the intended native wrist bend. The position solver recomputes
        // its offset after each elbow/shoulder update rather than treating the
        // wrist pivot as the palm, which would leave a visible gap.
        var handAngle=NativeLimbIk.Angles(BodyPartType.Hand,chain.Hand.Layout.PoseIndex,
            NativeLimbIk.Rotation(chain.Hand.Local.Rotation));
        var handRotation=NativeLimbIk.Rotation(chain.HandLimit.Resolve(BodyPartType.Hand,chain.Hand.Layout.PoseIndex,handAngle).Rotation);
        var parentRotation=chain.Parent.JointTransform;parentRotation.Translation=Vector3.Zero;
        if(!Matrix4x4.Invert(parentRotation,out var inverseRotation))return false;
        var currentRotation=chain.Hand.JointTransform;currentRotation.Translation=Vector3.Zero;
        var initialOffset=Vector3.TransformNormal(anchor,currentRotation*inverseRotation);
        foreach(var pole in new[]{outward,-Vector3.UnitZ,-Vector3.UnitY,outward-Vector3.UnitZ,outward-Vector3.UnitY,Vector3.UnitZ})
        {
            var offset=initialOffset;
            for(var i=0;i<10;i++)
            {
                if(!NativeLimbIk.TrySolve(localTarget-offset,pole,chain.Lower.Layout.Pivot.Length(),chain.Hand.Layout.Pivot.Length(),
                    BodyPartType.UpperArm,side,chain.UpperLimit,chain.LowerLimit,out var u,out var l))break;
                var a=NativeLimbIk.Rotation(chain.UpperLimit.Resolve(BodyPartType.UpperArm,side,u).Rotation);
                var b=NativeLimbIk.Rotation(chain.LowerLimit.Resolve(BodyPartType.LowerArm,chain.Lower.Layout.PoseIndex,l).Rotation);
                var actualWrist=Vector3.TransformNormal(chain.Lower.Layout.Pivot,a)+Vector3.TransformNormal(chain.Hand.Layout.Pivot,b*a);
                offset=Vector3.TransformNormal(anchor,handRotation*b*a);
                if(Vector3.Distance(actualWrist+offset,localTarget)>ToleranceMetres)continue;
                shoulder=u;elbow=l;wrist=handAngle;return true;
            }
        }
        return false;
    }
}
