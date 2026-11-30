using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;

public sealed record PhysicalSnapCandidate(AnchorSlotRef Slot,string ChildAnchorSlotId,
    Transform3D SnappedTransform,double Distance);

/// <summary>Physical geometry for the existing assembly graph. Attachment
/// feasibility remains owned by IAssemblyQueryService, not the renderer.</summary>
public sealed class PhysicalAssemblySnap(IAssemblyQueryService queries)
{
    public static Vector3 AnchorPosition(Transform3D transform,AnchorVisualDef? anchor)
        =>new Vector3((float)transform.X,(float)transform.Y,(float)transform.Z)+Offset(transform,anchor);

    private static Vector3 Offset(Transform3D transform,AnchorVisualDef? anchor)
        =>Vector3.Transform(new Vector3((float)((anchor?.LocalX??0)*transform.ScaleX),
            (float)((anchor?.LocalY??0)*transform.ScaleY),(float)((anchor?.LocalZ??0)*transform.ScaleZ)),transform.Orientation());

    public static bool IsAligned(ItemInstance item,ConnectionInstance connection,IDefinitionStore definitions)
    {
        if(!item.Parts.TryGetValue(connection.ParentPartId,out var parent)||
           !item.Parts.TryGetValue(connection.ChildPartId,out var child)||
           !definitions.TryGetPart(parent.DefinitionId,out var parentDef)||
           !definitions.TryGetPart(child.DefinitionId,out var childDef))return false;
        var slot=parentDef.Anchors.FirstOrDefault(a=>a.Kind==connection.AnchorKind&&a.AnchorSlotId==connection.AnchorSlotId);
        if(slot is null)return false;
        var target=AnchorPosition(parent.Transform,slot.Visual);
        var anchors=childDef.Anchors.Where(a=>a.Kind==connection.AnchorKind).ToArray();
        if(anchors.Length==0)return false;
        if(slot.Visual is { } visual&&(visual.ChildLocalSnapX.HasValue||visual.ChildLocalSnapY.HasValue||visual.ChildLocalSnapZ.HasValue))
            return Vector3.Distance(target,AnchorPosition(child.Transform,new AnchorVisualDef(visual.ChildLocalSnapX??0,
                visual.ChildLocalSnapY??0,LocalZ:visual.ChildLocalSnapZ??0)))<=.001f;
        return anchors.Any(a=>Vector3.Distance(target,AnchorPosition(child.Transform,a.Visual))<=.001f);
    }

    public IReadOnlyList<PhysicalSnapCandidate> Find(ItemInstance item,EntityId childId,AnchorKind kind,
        double maxDistance,IDefinitionStore definitions,ValidationContext context)
    {
        if(!double.IsFinite(maxDistance)||maxDistance<=0)throw new ArgumentOutOfRangeException(nameof(maxDistance));
        if(!item.Parts.TryGetValue(childId,out var child)||!definitions.TryGetPart(child.DefinitionId,out var childDef))return [];
        var childAnchors=childDef.Anchors.Where(a=>a.Kind==kind).OrderBy(a=>a.AnchorSlotId,StringComparer.Ordinal).ToArray();
        var results=new List<PhysicalSnapCandidate>();
        foreach(var parent in item.Parts.Values.OrderBy(p=>p.PartId.Value))
        {
            if(parent.PartId==childId||!definitions.TryGetPart(parent.DefinitionId,out var parentDef))continue;
            foreach(var anchor in parentDef.Anchors.Where(a=>a.Kind==kind))
            {
                if(!queries.CanAttach(item,parent.PartId,childId,kind,anchor.AnchorSlotId,definitions,context).IsAttachable)continue;
                var position=AnchorPosition(parent.Transform,anchor.Visual);
                var radius=(anchor.Visual?.SnapRadiusLocal??.25)*Math.Min(Math.Abs(parent.Transform.ScaleX),
                    Math.Min(Math.Abs(parent.Transform.ScaleY),Math.Abs(parent.Transform.ScaleZ)));
                var limit=Math.Min(radius,maxDistance);
                if(limit<=0||!double.IsFinite(limit))continue;
                var best=childAnchors.Select(a=>(Anchor:a,Distance:Vector3.Distance(position,AnchorPosition(child.Transform,a.Visual))))
                    .Where(a=>float.IsFinite(a.Distance)&&a.Distance<=limit)
                    .OrderBy(a=>a.Distance).FirstOrDefault();
                if(best.Anchor is null)continue;
                // Preserve the legacy relative snap rotation in full 3D:
                // parent orientation, authored Z snap angle, child orientation.
                var snapRotation=Quaternion.CreateFromAxisAngle(Vector3.UnitZ,
                    (float)((anchor.Visual?.SnapRotationDeg??0)*Math.PI/180));
                var oriented=child.Transform.WithOrientation(parent.Transform.Orientation()*snapRotation*child.Transform.Orientation());
                var childVisual=best.Anchor.Visual;
                if(anchor.Visual is { } parentVisual&&(parentVisual.ChildLocalSnapX.HasValue||
                    parentVisual.ChildLocalSnapY.HasValue||parentVisual.ChildLocalSnapZ.HasValue))
                    childVisual=new AnchorVisualDef(parentVisual.ChildLocalSnapX??0,parentVisual.ChildLocalSnapY??0,
                        LocalZ:parentVisual.ChildLocalSnapZ??0);
                var offset=Offset(oriented,childVisual);
                var target=position-offset;
                var snapped=oriented with{X=target.X,Y=target.Y,Z=target.Z};
                results.Add(new(new AnchorSlotRef(parent.PartId,anchor.AnchorSlotId,kind),
                    best.Anchor.AnchorSlotId,snapped,best.Distance));
            }
        }
        return results.OrderBy(c=>c.Distance).ThenBy(c=>c.Slot.PartId.Value)
            .ThenBy(c=>c.Slot.AnchorSlotId,StringComparer.Ordinal).ToArray();
    }
}
