namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// One selectable row in a multi-item pickup menu.
/// </summary>
public sealed record PickupChoiceEntry(
    string Id,
    string DisplayName,
    string? Subtitle = null);
