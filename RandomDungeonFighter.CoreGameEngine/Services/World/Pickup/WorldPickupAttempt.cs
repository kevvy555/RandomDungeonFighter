namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Outcome of a single pickup-target attempt at a tile position.
/// </summary>
public readonly record struct WorldPickupAttempt(bool Handled, bool Success, string Message)
{
    public static WorldPickupAttempt NotInRange => new(false, false, string.Empty);

    public static WorldPickupAttempt Failed(string message) => new(true, false, message);

    public static WorldPickupAttempt Succeeded(string message) => new(true, true, message);
}
