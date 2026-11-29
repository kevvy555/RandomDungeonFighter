using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Godot.Game.Input;

/// <summary>Frame-based action state using existing Core key maps, independent of native event objects.</summary>
public sealed class GodotInputActionSource(IKeyMap keyMap) : IInputActionSource
{
    private readonly HashSet<GameKey> _held = new();
    private readonly HashSet<GameKey> _pendingPress = new();
    private readonly HashSet<GameKey> _suppressed = new();
    private readonly HashSet<GameKey> _pressed = new();
    private bool _blocked;

    public void SetKey(GameKey key, bool down)
    {
        if (down)
        {
            if (_held.Add(key))
                _pendingPress.Add(key);
            if (_blocked)
                _suppressed.Add(key);
        }
        else
        {
            _held.Remove(key);
            _suppressed.Remove(key);
            _pendingPress.Remove(key);
            _pressed.Remove(key);
        }
    }

    public void BeginFrame(bool capturedByUi)
    {
        _blocked = capturedByUi;
        _pressed.Clear();
        if (capturedByUi)
            _suppressed.UnionWith(_held);
        else
            foreach (var key in _pendingPress)
                if (!_suppressed.Contains(key))
                    _pressed.Add(key);

        _pendingPress.Clear();
    }

    public bool IsPressed(InputAction action)
        => !_blocked && keyMap.Bindings.TryGetValue(action, out var keys) && keys.Any(IsKeyHeld);

    public bool WasPressed(InputAction action)
        => !_blocked && keyMap.Bindings.TryGetValue(action, out var keys) && keys.Any(_pressed.Contains);

    public bool IsModifierHeld(InputModifier modifier)
        => !_blocked && modifier == InputModifier.Shift &&
            (IsKeyHeld(GameKey.LeftShift) || IsKeyHeld(GameKey.RightShift));

    private bool IsKeyHeld(GameKey key) => _held.Contains(key) && !_suppressed.Contains(key);

    public InputState ReadMovement() => new(
        Up: IsPressed(InputAction.MoveUp), Down: IsPressed(InputAction.MoveDown),
        Left: IsPressed(InputAction.MoveLeft), Right: IsPressed(InputAction.MoveRight),
        TurnLeft: IsPressed(InputAction.TurnLeft), TurnRight: IsPressed(InputAction.TurnRight),
        StrafeLeft: IsPressed(InputAction.StrafeLeft), StrafeRight: IsPressed(InputAction.StrafeRight),
        Run: IsPressed(InputAction.Run), Jump: IsPressed(InputAction.Jump));

    public void Reset()
    {
        _held.Clear();
        _pendingPress.Clear();
        _suppressed.Clear();
        _pressed.Clear();
        _blocked = false;
    }
}
