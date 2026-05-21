using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Flat list of pickup options shown in the multi-item choice popup.
/// </summary>
public sealed record PickupChoiceMenu(
    IReadOnlyList<PickupChoiceEntry> Entries,
    string Title = "Take");
