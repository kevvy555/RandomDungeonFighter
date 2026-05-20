namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Reason a world item pickup attempt failed.
/// </summary>
public enum PickupFailReason
{
    None,
    NoSpace,
    InvalidItem,
    NotPickupable,
    NoCharacter
}

/// <summary>
/// Result of a <see cref="Services.World.WorldItemPickupService"/> pickup call.
/// </summary>
public sealed class PickupResult
{
    public static readonly PickupResult NoSpace =
        new(false, PickupFailReason.NoSpace, "No space to carry", removeFromWorld: false);

    public static readonly PickupResult InvalidItem =
        new(false, PickupFailReason.InvalidItem, "Cannot pick up.", removeFromWorld: false);

    public static readonly PickupResult NotPickupable =
        new(false, PickupFailReason.NotPickupable, "Cannot pick that up.", removeFromWorld: false);

    private PickupResult(bool success, PickupFailReason failReason, string message, bool removeFromWorld)
    {
        Success = success;
        FailReason = failReason;
        Message = message;
        RemoveFromWorld = removeFromWorld;
    }

    public static PickupResult Succeeded(string itemName) =>
        new(true, PickupFailReason.None, $"Picked up {itemName}!", removeFromWorld: true);

    public static PickupResult SucceededWithMessage(string message) =>
        new(true, PickupFailReason.None, message, removeFromWorld: true);

    public static PickupResult WearFailed(string message) =>
        new(false, PickupFailReason.NoSpace, message, removeFromWorld: false);

    public static PickupResult SalvageWithoutCharacter() =>
        new(true, PickupFailReason.NoCharacter, "Picked up broken part!", removeFromWorld: true);

    /// <summary>Whether the pickup succeeded.</summary>
    public bool Success { get; }

    /// <summary>Reason for failure, or <see cref="PickupFailReason.None"/> on success.</summary>
    public PickupFailReason FailReason { get; }

    /// <summary>Player-facing message to display as floating text.</summary>
    public string Message { get; }

    /// <summary>Whether the caller should remove the world target after showing feedback.</summary>
    public bool RemoveFromWorld { get; }
}
