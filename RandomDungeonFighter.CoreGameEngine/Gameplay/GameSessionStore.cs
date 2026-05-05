using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public static class GameSessionStore
{
    public static GameSession? Current { get; set; }

    /// <summary>
    /// Creates a new session on a basic celestial body (solid rock with spawn chamber).
    /// </summary>
    public static GameSession StartOnCelestialBody(EntityId characterId, SessionConfig config, int minRadius = 1, int maxRadius = 5)
    {
        Current = GameSession.CreateOnCelestialBody(characterId, config, minRadius, maxRadius);
        return Current;
    }

    public static void Clear() => Current = null;
}
