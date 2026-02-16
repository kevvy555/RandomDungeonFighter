using Microsoft.Xna.Framework.Input;

namespace RandomDungeonFighter.Desktop.Input;

public class MouseManager
{
    private MouseState _prevMouse;
    private MouseState _currentMouse;

    public void Update(MouseState currentMouse)
    {
        _prevMouse = _currentMouse;
        _currentMouse = currentMouse;
    }

    public bool WasClicked(MouseState current)
        => current.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

    public bool WasReleased(MouseState current)
        => current.LeftButton == ButtonState.Released && _prevMouse.LeftButton == ButtonState.Pressed;

    public bool IsPressed(MouseState current)
        => current.LeftButton == ButtonState.Pressed;

    public MouseState PreviousMouseState => _prevMouse;
}
