using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Reason a <see cref="PlacedPickupService.TryPickup"/> attempt failed.
/// </summary>
public enum PickupFailReason
{
    None,
    NoSpace,
    InvalidItem,
    NotPickupable
}

/// <summary>
/// Result of a <see cref="PlacedPickupService.TryPickup"/> call.
/// </summary>
public sealed class PickupResult
{
    public static readonly PickupResult NoSpace =
        new(false, PickupFailReason.NoSpace, "No space!");

    public static readonly PickupResult InvalidItem =
        new(false, PickupFailReason.InvalidItem, "Cannot pick up.");

    public static readonly PickupResult NotPickupable =
        new(false, PickupFailReason.NotPickupable, "Cannot pick that up.");

    private PickupResult(bool success, PickupFailReason failReason, string message)
    {
        Success = success;
        FailReason = failReason;
        Message = message;
    }

    public static PickupResult Succeeded(string itemName) =>
        new(true, PickupFailReason.None, $"Picked up {itemName}!");

    /// <summary>Whether the pickup succeeded.</summary>
    public bool Success { get; }

    /// <summary>Reason for failure, or <see cref="PickupFailReason.None"/> on success.</summary>
    public PickupFailReason FailReason { get; }

    /// <summary>Player-facing message to display as floating text.</summary>
    public string Message { get; }
}
