using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public static class DungeonSessionStore
{
    public static DungeonSession? Current { get; set; }

    public static DungeonSession StartNew(EntityId characterId, DungeonSessionConfig config)
    {
        Current = DungeonSession.Create(characterId, config);
        return Current;
    }

    public static void Clear() => Current = null;
}
