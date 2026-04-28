namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Gameplay tier that distinguishes boss-rank monsters from normal ones.
/// This is separate from <see cref="SimulationTier"/> which controls CPU budget.
/// </summary>
public enum MonsterTier
{
    /// <summary>Standard monster spawned by the budget system.</summary>
    Normal,

    /// <summary>Boss-tier monster — objective target, stronger stats, larger body.</summary>
    Boss
}
