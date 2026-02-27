using Microsoft.Xna.Framework;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.UI.Helpers
{
    /// <summary>
    /// Custom Skin class that extends the base Nez Skin with game-specific styling,
    /// including default shadow colors and offsets for custom controls like FancyLabel.
    /// </summary>
    public class GameSkin : Skin
    {
        /// <summary>
        /// Default shadow color used for drop shadow effects in UI controls.
        /// </summary>
        public Color DefaultShadowColor { get; set; }

        /// <summary>
        /// Default shadow offset (x, y) for drop shadow effects in UI controls.
        /// </summary>
        public Vector2 DefaultShadowOffset { get; set; }

        /// <summary>
        /// Creates a new GameSkin with default shadow settings.
        /// </summary>
        public GameSkin()
        {
            DefaultShadowColor = new Color(46, 30, 3); // Brown shadow color
            DefaultShadowOffset = new Vector2(3f, 3f);  // 3px right and down
        }

        /// <summary>
        /// Creates a new GameSkin with custom shadow settings.
        /// </summary>
        public GameSkin(Color shadowColor, Vector2 shadowOffset)
        {
            DefaultShadowColor = shadowColor;
            DefaultShadowOffset = shadowOffset;
        }
    }
}
