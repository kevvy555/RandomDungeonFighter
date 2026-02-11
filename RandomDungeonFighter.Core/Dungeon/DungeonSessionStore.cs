namespace RandomDungeonFighter.Core.Dungeon;

public static class DungeonSessionStore
{
    public static DungeonSession? Current { get; private set; }

    public static DungeonSession StartNew(Guid characterId, DungeonSessionConfig config)
    {
        Current = DungeonSession.Create(characterId, config);
        return Current;
    }

    public static void Clear() => Current = null;
}
