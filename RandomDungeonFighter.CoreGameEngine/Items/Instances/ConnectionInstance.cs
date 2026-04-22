using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed record ConnectionInstance(
        EntityId ParentPartId,
        EntityId ChildPartId,
        AnchorKind AnchorKind,
        string? AnchorSlotId);
}
