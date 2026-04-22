using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public static class GameSessionStore
{
    public static GameSession? Current { get; set; }

    public static GameSession StartNew(EntityId characterId, SessionConfig config)
    {
        Current = GameSession.Create(characterId, config);
        return Current;
    }

    /// <summary>
    /// Creates a new session using the spatial engine (v4 architecture).
    /// </summary>
    public static GameSession StartNewWithSpatial(EntityId characterId, SessionConfig config)
    {
        Current = GameSession.CreateWithSpatial(characterId, config);
        return Current;
    }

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
