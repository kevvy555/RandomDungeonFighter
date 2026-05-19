using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// A single floor object selected by click hit-testing.
/// </summary>
public readonly record struct PickupClickTarget(
    PickupClickTargetKind Kind,
    int ListIndex,
    EntityId? EntityId = null,
    Guid? PlacedObjectId = null);
