namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public static class GameSessionStore
{
    public static GameSession? Current { get; set; }

    public static void Clear() => Current = null;
}
