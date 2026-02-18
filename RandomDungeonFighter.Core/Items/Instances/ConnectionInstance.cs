using RandomDungeonFighter.Core.Items.Common;

namespace RandomDungeonFighter.Core.Items.Instances
{
    public sealed record ConnectionInstance(
        EntityId ParentPartId,
        EntityId ChildPartId,
        AnchorKind AnchorKind,
        string? AnchorSlotId);
}
