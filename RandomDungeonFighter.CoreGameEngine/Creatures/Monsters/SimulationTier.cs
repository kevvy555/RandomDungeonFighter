namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Simulation tier determines how much CPU is spent on a monster
/// based on its distance from the player.
/// </summary>
public enum SimulationTier
{
    /// <summary>Full AI, animation, pathfinding — monster is near the player.</summary>
    Full,

    /// <summary>Simplified AI with less frequent updates — monster is in nearby rooms.</summary>
    Reduced,

    /// <summary>Minimal bookkeeping only — monster is far away or off-screen.</summary>
    Dormant
}
