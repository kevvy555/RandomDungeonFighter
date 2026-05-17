using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Input;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Services.GameInput;

/// <summary>
/// XNA/MonoGame implementation of <see cref="IInputActionSource"/>.
/// Accepts a scene-specific <see cref="IKeyMap"/> so each scene can have its own bindings.
/// All physical key translation (GameKey -> XNA Keys) is isolated here.
/// Which logical action uses which GameKey is defined in Core key maps (for example DungeonKeyMap).
/// </summary>
public sealed class NezInputActionSource : IInputActionSource
{
    /// <summary>
    /// Translates engine-agnostic <see cref="GameKey"/> values to XNA <see cref="Keys"/>.
    /// This is the only place in the codebase that references XNA Keys for input binding purposes.
    /// </summary>
    private static readonly IReadOnlyDictionary<GameKey, Keys> XnaKeyMap = new Dictionary<GameKey, Keys>
    {
        // Letters
        [GameKey.A] = Keys.A,
        [GameKey.B] = Keys.B,
        [GameKey.D] = Keys.D,
        [GameKey.E] = Keys.E,
        [GameKey.F] = Keys.F,
        [GameKey.G] = Keys.G,
        [GameKey.I] = Keys.I,
        [GameKey.J] = Keys.J,
        [GameKey.K] = Keys.K,
        [GameKey.N] = Keys.N,
        [GameKey.O] = Keys.O,
        [GameKey.Q] = Keys.Q,
        [GameKey.R] = Keys.R,
        [GameKey.S] = Keys.S,
        [GameKey.T] = Keys.T,
        [GameKey.U] = Keys.U,
        [GameKey.W] = Keys.W,
        [GameKey.X] = Keys.X,
        [GameKey.Y] = Keys.Y,
        [GameKey.Z] = Keys.Z,

        // Arrow keys
        [GameKey.Up]    = Keys.Up,
        [GameKey.Down]  = Keys.Down,
        [GameKey.Left]  = Keys.Left,
        [GameKey.Right] = Keys.Right,

        // Function keys
        [GameKey.F1]  = Keys.F1,
        [GameKey.F2]  = Keys.F2,
        [GameKey.F3]  = Keys.F3,
        [GameKey.F4]  = Keys.F4,
        [GameKey.F5]  = Keys.F5,
        [GameKey.F6]  = Keys.F6,
        [GameKey.F7]  = Keys.F7,
        [GameKey.F8]  = Keys.F8,
        [GameKey.F9]  = Keys.F9,
        [GameKey.F10] = Keys.F10,
        [GameKey.F11] = Keys.F11,
        [GameKey.F12] = Keys.F12,

        // Number row
        [GameKey.D0] = Keys.D0,
        [GameKey.D1] = Keys.D1,
        [GameKey.D2] = Keys.D2,
        [GameKey.D3] = Keys.D3,
        [GameKey.D4] = Keys.D4,
        [GameKey.D5] = Keys.D5,
        [GameKey.D6] = Keys.D6,
        [GameKey.D7] = Keys.D7,
        [GameKey.D8] = Keys.D8,
        [GameKey.D9] = Keys.D9,

        // Symbols / punctuation
        [GameKey.OemPlus]          = Keys.OemPlus,
        [GameKey.OemMinus]         = Keys.OemMinus,
        [GameKey.OemOpenBrackets]  = Keys.OemOpenBrackets,
        [GameKey.OemCloseBrackets] = Keys.OemCloseBrackets,
        [GameKey.OemQuotes]        = Keys.OemQuotes,
        [GameKey.OemPipe]          = Keys.OemPipe,
        [GameKey.OemSemicolon]     = Keys.OemSemicolon,

        // Control keys
        [GameKey.Escape]     = Keys.Escape,
        [GameKey.Enter]      = Keys.Enter,
        [GameKey.Back]       = Keys.Back,
        [GameKey.Space]      = Keys.Space,
        [GameKey.Delete]     = Keys.Delete,
        [GameKey.LeftShift]  = Keys.LeftShift,
        [GameKey.RightShift] = Keys.RightShift,

        // Navigation cluster
        [GameKey.PageUp]   = Keys.PageUp,
        [GameKey.PageDown] = Keys.PageDown,
        [GameKey.Home]     = Keys.Home,
        [GameKey.End]      = Keys.End,
        [GameKey.Insert]   = Keys.Insert,
    };

    private readonly IKeyMap _keyMap;
    private KeyboardState _previous;
    private KeyboardState _current;

    public NezInputActionSource(IKeyMap keyMap)
    {
        _keyMap = keyMap;
    }

    public void Update()
    {
        _previous = _current;
        _current = Keyboard.GetState();
    }

    public bool IsPressed(InputAction action)
    {
        return _keyMap.Bindings.TryGetValue(action, out var gameKeys)
            && gameKeys.Any(gk => XnaKeyMap.TryGetValue(gk, out var xnaKey) && _current.IsKeyDown(xnaKey));
    }

    public bool WasPressed(InputAction action)
    {
        return _keyMap.Bindings.TryGetValue(action, out var gameKeys)
            && gameKeys.Any(gk => XnaKeyMap.TryGetValue(gk, out var xnaKey)
                               && _current.IsKeyDown(xnaKey)
                               && !_previous.IsKeyDown(xnaKey));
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

