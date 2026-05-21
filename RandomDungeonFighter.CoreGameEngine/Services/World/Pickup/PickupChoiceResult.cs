namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Outcome of attempting to pick up one menu entry.
/// </summary>
public readonly record struct PickupChoiceResult(bool Success, string Message)
{
    public static PickupChoiceResult Succeeded(string message) => new(true, message);
    public static PickupChoiceResult Failed(string message) => new(false, message);
}
