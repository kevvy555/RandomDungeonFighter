using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries
{
    public sealed record AnchorSlotRef(
        EntityId PartId,
        string AnchorSlotId,
        AnchorKind AnchorKind);

    public sealed record SnapCandidate(
        AnchorSlotRef Slot,
        double Score,
        Transform2D SnappedChildTransform,
        IReadOnlyList<string> Reasons);

    public sealed record SnapQuery(
        EntityId DraggedChildPartId,
        double CursorWorldX,
        double CursorWorldY,
        AnchorKind AnchorKind,
        double MaxSnapDistanceWorld,
        int MaxResults);

    public sealed record AttachmentFeasibility(
        bool IsAttachable,
        IReadOnlyList<string> Reasons);
}
