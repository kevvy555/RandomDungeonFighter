namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// Uniquely identifies a dungeon scenario within a session (per celestial body and dungeon index).
/// </summary>
public readonly record struct DungeonScenarioKey(Guid CelestialBodyRegionId, int DungeonIndex)
{
    public override int GetHashCode() => HashCode.Combine(CelestialBodyRegionId, DungeonIndex);
}
