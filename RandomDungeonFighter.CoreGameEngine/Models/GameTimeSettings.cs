namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Configuration for in-game time progression.
/// </summary>
public sealed class GameTimeSettings
{
    /// <summary>
    /// Multiplier applied to real-time delta to produce game-time delta.
    /// At 10.0, one real second equals ten game seconds.
    /// </summary>
    public double GameTimeMultiplier { get; set; } = 10.0;
}
