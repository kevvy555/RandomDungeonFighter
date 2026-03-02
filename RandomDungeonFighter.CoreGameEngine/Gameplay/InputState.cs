namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public readonly record struct InputState(bool Up, bool Down, bool Left, bool Right)
{
    public static InputState None => new(false, false, false, false);
}
