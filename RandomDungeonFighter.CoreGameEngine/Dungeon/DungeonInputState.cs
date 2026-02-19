namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public readonly record struct DungeonInputState(bool Up, bool Down, bool Left, bool Right)
{
    public static DungeonInputState None => new(false, false, false, false);
}
