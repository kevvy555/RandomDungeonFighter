using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;

namespace RandomDungeonFighter.GraphicsEngine.Services.GameInput;

/// <summary>
/// Maps OS-reported mouse coordinates (often tied to <see cref="GameWindow.ClientBounds"/> / DPI)
/// into the graphics <see cref="Viewport"/> space Nez uses for layout and hit-testing.
/// </summary>
public static class ViewportMouseInput
{
    /// <summary>
    /// When client and viewport sizes differ, remaps mouse from client space to viewport (backbuffer) space.
    /// </summary>
    public static bool TryRemapClientMouseToViewport(
        int mouseX,
        int mouseY,
        int clientWidth,
        int clientHeight,
        int viewportWidth,
        int viewportHeight,
        out int remappedX,
        out int remappedY)
    {
        remappedX = mouseX;
        remappedY = mouseY;

        if (clientWidth <= 0 || clientHeight <= 0 || viewportWidth <= 0 || viewportHeight <= 0)
            return false;

        var scaleX = viewportWidth / (float)clientWidth;
        var scaleY = viewportHeight / (float)clientHeight;
        if (Math.Abs(scaleX - 1f) < 0.0005f && Math.Abs(scaleY - 1f) < 0.0005f)
            return false;

        remappedX = (int)Math.Round(mouseX * scaleX);
        remappedY = (int)Math.Round(mouseY * scaleY);
        remappedX = Math.Clamp(remappedX, 0, Math.Max(0, viewportWidth - 1));
        remappedY = Math.Clamp(remappedY, 0, Math.Max(0, viewportHeight - 1));
        return remappedX != mouseX || remappedY != mouseY;
    }
}

/// <summary>
/// Runs after Nez <see cref="Nez.Input.Update"/> and before <see cref="Scene.Update"/> so UI and gameplay
/// see corrected mouse coordinates on Windows when client size and backbuffer viewport diverge.
/// </summary>
public sealed class MouseViewportAlignmentManager : GlobalManager
{
    public override void Update()
    {
        if (Core.Instance is not Game game || game.GraphicsDevice is null || game.Window is null)
            return;

        var vp = game.GraphicsDevice.Viewport;
        var cb = game.Window.ClientBounds;
        var m = Nez.Input.CurrentMouseState;

        if (!ViewportMouseInput.TryRemapClientMouseToViewport(
                m.X, m.Y, cb.Width, cb.Height, vp.Width, vp.Height, out var nx, out var ny))
            return;

        Nez.Input.SetCurrentMouseState(new MouseState(
            nx,
            ny,
            m.ScrollWheelValue,
            m.LeftButton,
            m.MiddleButton,
            m.RightButton,
            m.XButton1,
            m.XButton2));
    }
}
