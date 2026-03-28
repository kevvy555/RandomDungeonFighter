using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Input;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.GameInput;

public sealed class NezInputActionSource : IInputActionSource
{
    private static readonly IReadOnlyDictionary<InputAction, Keys[]> KeyMap = new Dictionary<InputAction, Keys[]>
    {
        [InputAction.MoveUp] = [Keys.W, Keys.Up],
        [InputAction.MoveDown] = [Keys.S, Keys.Down],
        [InputAction.MoveLeft] = [Keys.A, Keys.Left],
        [InputAction.MoveRight] = [Keys.D, Keys.Right],
        [InputAction.TurnLeft] = [Keys.A, Keys.Left],
        [InputAction.TurnRight] = [Keys.D, Keys.Right],
        [InputAction.StrafeLeft] = [Keys.Q],
        [InputAction.StrafeRight] = [Keys.E],
        [InputAction.Run] = [Keys.LeftShift, Keys.RightShift],
        [InputAction.Jump] = [Keys.Space],
        [InputAction.MenuUp] = [Keys.Up],
        [InputAction.MenuDown] = [Keys.Down],
        [InputAction.MenuLeft] = [Keys.OemOpenBrackets, Keys.Left],
        [InputAction.MenuRight] = [Keys.OemCloseBrackets, Keys.Right],
        [InputAction.Confirm] = [Keys.Enter, Keys.Space],
        [InputAction.Cancel] = [Keys.Escape, Keys.Back],
        [InputAction.Retry] = [Keys.T],
        [InputAction.HostGame] = [Keys.H],
        [InputAction.JoinGame] = [Keys.J],
        [InputAction.LeaveGame] = [Keys.L],
        [InputAction.LevelUp] = [Keys.O],
        [InputAction.LevelDown] = [Keys.L],
        [InputAction.MoveZUp] = [Keys.R],
        [InputAction.MoveZDown] = [Keys.F],
        [InputAction.ToggleSdf] = [Keys.F1],
        [InputAction.ToggleContours] = [Keys.F2],
        [InputAction.ToggleMask] = [Keys.F3],
        [InputAction.ToggleDistanceField] = [Keys.F4],
        [InputAction.ToggleFloor] = [Keys.F5],
        [InputAction.ToggleInteriorWalls] = [Keys.F6],
        [InputAction.ToggleExteriorWalls] = [Keys.F7],
        [InputAction.TogglePlayer] = [Keys.F8],
        [InputAction.SpeedUp] = [Keys.Z],
        [InputAction.SpeedDown] = [Keys.X],
        [InputAction.CycleEntryNext] = [Keys.R],
        [InputAction.CycleEntryPrev] = [Keys.OemOpenBrackets]
    };

    private KeyboardState _previous;
    private KeyboardState _current;

    public void Update()
    {
        _previous = _current;
        _current = Keyboard.GetState();
    }

    public bool IsPressed(InputAction action)
    {
        return KeyMap.TryGetValue(action, out var keys) && keys.Any(k => _current.IsKeyDown(k));
    }

    public bool WasPressed(InputAction action)
    {
        return KeyMap.TryGetValue(action, out var keys) && keys.Any(k => _current.IsKeyDown(k) && !_previous.IsKeyDown(k));
    }

    public bool IsModifierHeld(InputModifier modifier)
    {
        return modifier switch
        {
            InputModifier.Shift => _current.IsKeyDown(Keys.LeftShift) || _current.IsKeyDown(Keys.RightShift),
            _ => false
        };
    }
}
