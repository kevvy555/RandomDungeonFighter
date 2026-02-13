using Microsoft.Xna.Framework.Input;

namespace RandomDungeonFighter.Desktop.Input;

public class KeyboardManager
{
    private KeyboardState _prevKeyboard;

    public void Update(KeyboardState currentKeyboard)
    {
        _prevKeyboard = currentKeyboard;
    }

    public bool WasPressed(KeyboardState current, Keys key)
        => current.IsKeyDown(key) && !_prevKeyboard.IsKeyDown(key);

    public bool WasReleased(KeyboardState current, Keys key)
        => !current.IsKeyDown(key) && _prevKeyboard.IsKeyDown(key);

    public bool IsPressed(KeyboardState current, Keys key)
        => current.IsKeyDown(key);

    public KeyboardState PreviousKeyboardState => _prevKeyboard;
}
