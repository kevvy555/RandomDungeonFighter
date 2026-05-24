using Microsoft.Xna.Framework.Input;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

/// <summary>
/// Presentation and input rules for <see cref="GameOverScene"/>.
/// </summary>
public static class GameOverScenePolicy
{
    public static readonly Microsoft.Xna.Framework.Color BackgroundColor = new(20, 0, 0);

    public static bool ShouldReturnToMenuOnKey(Keys key) =>
        key is Keys.Enter or Keys.Escape;
}
