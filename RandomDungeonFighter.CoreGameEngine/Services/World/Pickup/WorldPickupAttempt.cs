using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Outcome of a single pickup-target attempt at a tile position.
/// </summary>
public readonly record struct WorldPickupAttempt(
    bool Handled,
    bool Success,
    string Message,
    EntityId? PickedItemId = null)
{
    public static WorldPickupAttempt NotInRange => new(false, false, string.Empty);

    public static WorldPickupAttempt Failed(string message) => new(true, false, message);

    public static WorldPickupAttempt Succeeded(string message, EntityId? pickedItemId = null) =>
        new(true, true, message, pickedItemId);
}
