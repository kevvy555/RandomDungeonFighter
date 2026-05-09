using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Player;

/// <summary>
/// Up = forward, Down = backward, Left/Right = legacy (unused with 360° movement).
/// TurnLeft/TurnRight = rotate character, StrafeLeft/StrafeRight = sidestep.
/// </summary>
public readonly record struct InputState(
    bool Up, bool Down, bool Left, bool Right,
    bool TurnLeft = false, bool TurnRight = false,
    bool StrafeLeft = false, bool StrafeRight = false,
    bool Run = false, bool Jump = false)
{
    public static InputState None => new(false, false, false, false);
}
