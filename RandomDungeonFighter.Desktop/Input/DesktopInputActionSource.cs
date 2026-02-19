using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Desktop.Input;

public sealed class DesktopInputActionSource : IInputActionSource
{
    private static readonly IReadOnlyDictionary<InputAction, Keys[]> KeyMap = new Dictionary<InputAction, Keys[]>
    {
        [InputAction.MoveUp] = new[] { Keys.W, Keys.Up },
        [InputAction.MoveDown] = new[] { Keys.S, Keys.Down },
        [InputAction.MoveLeft] = new[] { Keys.A, Keys.Left },
        [InputAction.MoveRight] = new[] { Keys.D, Keys.Right },
        [InputAction.MenuUp] = new[] { Keys.Up },
        [InputAction.MenuDown] = new[] { Keys.Down },
        [InputAction.MenuLeft] = new[] { Keys.OemOpenBrackets, Keys.Left },
        [InputAction.MenuRight] = new[] { Keys.OemCloseBrackets, Keys.Right },
        [InputAction.Confirm] = new[] { Keys.Enter, Keys.Space },
        [InputAction.Cancel] = new[] { Keys.Escape, Keys.Back },
        [InputAction.Retry] = new[] { Keys.R },
        [InputAction.HostGame] = new[] { Keys.H },
        [InputAction.JoinGame] = new[] { Keys.J },
        [InputAction.LeaveGame] = new[] { Keys.L },
        [InputAction.LevelUp] = new[] { Keys.O },
        [InputAction.LevelDown] = new[] { Keys.L },
        [InputAction.ToggleSdf] = new[] { Keys.F1 },
        [InputAction.ToggleContours] = new[] { Keys.F2 },
        [InputAction.ToggleMask] = new[] { Keys.F3 },
        [InputAction.ToggleDistanceField] = new[] { Keys.F4 },
        [InputAction.ToggleFloor] = new[] { Keys.F5 },
        [InputAction.ToggleInteriorWalls] = new[] { Keys.F6 },
        [InputAction.ToggleExteriorWalls] = new[] { Keys.F7 },
        [InputAction.TogglePlayer] = new[] { Keys.F8 }
    };

    private KeyboardState _previous;
    private KeyboardState _current;

    public void Update()
    {
        Update(Keyboard.GetState());
    }

    public void Update(KeyboardState current)
    {
        _previous = _current;
        _current = current;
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
