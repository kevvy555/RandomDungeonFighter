using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>The root component of the equipped assembly is centered at this
/// anatomical palm anchor. Both pose IK and mesh presentation consume it.</summary>
public static class PhysicalGripGeometry
{
    public static Vector3 PalmAnchor(RigPart hand)=>hand.MeshCenter+new Vector3(0,0,hand.Size.Z*.6f);
    public static Vector3 PalmPoint(PhysicalRigJoint hand)=>Vector3.Transform(PalmAnchor(hand.Layout),hand.JointTransform);

    public static IEnumerable<Vector3> SupportTargets(ItemInstance weapon,PhysicalRigJoint primary,RigPart support)
    {
        if(!weapon.Parts.TryGetValue(weapon.RootPartId,out var root)||root.Durability.Current01<=0)yield break;
        var half=(float)(Math.Abs(root.Height*root.Transform.ScaleY)*PhysicalItemMeasurements.CatalogueMetresPerUnit*.5);
        var spacing=(primary.Layout.Size.X+support.Size.X)*.5f;
        // Both hands must have room on the existing root grip, not on a
        // synthetic extension or another weapon part.
        if(!float.IsFinite(half)||half<spacing+support.Size.X*.5f)yield break;
        var q=root.Transform.Orientation();
        var axis=Vector3.Transform(Vector3.UnitY,new Quaternion(-q.X,q.Y,-q.Z,q.W));
        var anchor=PalmAnchor(primary.Layout);
        foreach(var sign in new[]{-1f,1f})
            yield return Vector3.Transform(anchor+axis*(spacing*sign),primary.JointTransform);
    }
}
