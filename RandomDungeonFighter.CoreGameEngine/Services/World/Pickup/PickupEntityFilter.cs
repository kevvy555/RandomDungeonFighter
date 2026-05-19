using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// When set, pickup targets process only the resolved click target (bounds already validated).
/// </summary>
public sealed class PickupEntityFilter
{
    public required PickupClickTargetKind Kind { get; init; }
    public int? ListIndex { get; init; }
    public EntityId? EntityId { get; init; }
    public Guid? PlacedObjectId { get; init; }

    public static PickupEntityFilter FromTarget(PickupClickTarget target) => new()
    {
        Kind = target.Kind,
        ListIndex = target.ListIndex,
        EntityId = target.EntityId,
        PlacedObjectId = target.PlacedObjectId
    };

    public bool Matches(PickupClickTargetKind kind, int listIndex) =>
        Kind == kind && ListIndex == listIndex;

    public bool Matches(PickupClickTargetKind kind, EntityId entityId) =>
        Kind == kind && EntityId == entityId;

    public bool Matches(PickupClickTargetKind kind, Guid placedObjectId) =>
        Kind == kind && PlacedObjectId == placedObjectId;
}
