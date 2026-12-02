using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>One intact equipped box in the same upright rig metres as the
/// shared body snapshot. Matrix maps the unit box [-.5,.5] to the posed rig.</summary>
public readonly record struct PhysicalHeldWeaponPart(EntityId PartId,Matrix4x4 MeshTransform);

public sealed record PhysicalHeldWeaponPose(EntityId HandId,Vector3 Palm,IReadOnlyList<PhysicalHeldWeaponPart> Parts)
{
    /// <summary>Resolve the recorded physical grip, not the animation's side
    /// preference. A stale severed hand or missing grip cannot create contact.</summary>
    public static PhysicalHeldWeaponPose? Create(PhysicalRigSnapshot snapshot,ItemInstance item,
        EquippedGripAssessment? grip=null)
    {
        if(snapshot.IsDead||item.LifecycleState==ItemLifecycleState.Broken||
           item.PhysicalLifecycleState==LifecycleState.Destroyed||
           !item.Parts.TryGetValue(item.RootPartId,out var root)||root.Durability.Current01<=0)return null;
        var detached=snapshot.Layout.GetDetachedPartIds();
        var hand=snapshot.Joints.FirstOrDefault(j=>j.Visible&&j.Layout.Part.PartType==BodyPartType.Hand&&
            j.Layout.Part.HeldItemId==item.ItemId&&!detached.Contains(j.Layout.Part.ComponentId)&&
            (grip is null||grip.ParticipatingHandIds.Contains(j.Layout.Part.ComponentId)));
        if(hand is null)return null;
        var anchor=PhysicalGripGeometry.PalmAnchor(hand.Layout);
        var parts=PhysicalItemGeometry.ForHeldItem(item,PhysicalItemGeometry.EquippedAssemblyScale)
            .Select(g=>new PhysicalHeldWeaponPart(g.PartId,
                Matrix4x4.CreateScale(g.Size)*Matrix4x4.CreateFromQuaternion(g.Orientation)*
                Matrix4x4.CreateTranslation(g.Center+anchor)*hand.JointTransform)).ToArray();
        return new(hand.Layout.Part.ComponentId,PhysicalGripGeometry.PalmPoint(hand),parts);
    }

    public SpatialCoordinate WorldPoint(PhysicalRigSnapshot snapshot,PhysicalRigFrame frame,
        SpatialCoordinate center,int size,Vector3 rigPoint)
        =>frame.Point(center,size,rigPoint,snapshot.Scale);
}
