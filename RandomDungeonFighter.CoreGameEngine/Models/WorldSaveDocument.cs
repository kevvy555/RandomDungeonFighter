using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Serializable document for world/celestial body state — persisted as savegame-world.json.
/// Contains all CelestialBody dig-states, monsters, corpses, dropped items, etc.
/// </summary>
public sealed class WorldSaveDocument
{
    public Dictionary<string, CelestialBodyStateDto> CelestialBodyStates { get; set; } = [];
}
