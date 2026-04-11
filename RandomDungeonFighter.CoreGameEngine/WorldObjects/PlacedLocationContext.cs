namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// The broad spatial context in which a <see cref="PlacedObject"/> exists.
/// </summary>
public enum PlacedLocationContext
{
    /// <summary>Inside a dungeon floor.</summary>
    Dungeon,

    /// <summary>On a planet or celestial-body surface.</summary>
    Surface,

    /// <summary>In open space between celestial bodies.</summary>
    Space,

    /// <summary>Inside a structure or container volume (e.g., a ship interior).</summary>
    Interior
}
