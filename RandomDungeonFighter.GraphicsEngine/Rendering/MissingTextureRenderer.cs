using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders a small bordered box containing the expected texture name
/// as a fallback when a texture is not available. Used as the default
/// rendering for any object that has no loaded texture.
/// </summary>
internal static class MissingTextureRenderer
{
    /// <summary>
    /// Draws a bordered rectangle with the texture name centered inside it.
    /// </summary>
    /// <param name="sb">Active sprite batch.</param>
    /// <param name="px">1x1 white pixel texture for drawing rectangles.</param>
    /// <param name="font">Font for rendering the name text.</param>
    /// <param name="textureName">The name of the missing texture to display.</param>
    /// <param name="rect">Destination rectangle for the fallback box.</param>
    /// <param name="borderColor">Border colour (default: OrangeRed).</param>
    /// <param name="bgColor">Background fill colour (default: semi-transparent dark grey).</param>
    public static void Draw(SpriteBatch sb, Texture2D px, SpriteFont font,
        string textureName, Rectangle rect,
        Color? borderColor = null, Color? bgColor = null)
    {
        var border = borderColor ?? Color.OrangeRed;
        var bg = bgColor ?? new Color(40, 40, 40, 180);

        // Background fill
        sb.Draw(px, rect, bg);

        // Border (1px on each edge)
        sb.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, 1), border);
        sb.Draw(px, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), border);
        sb.Draw(px, new Rectangle(rect.X, rect.Y, 1, rect.Height), border);
        sb.Draw(px, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), border);

        // Measure and scale text to fit inside the box with some padding
        if (string.IsNullOrEmpty(textureName)) return;

        var textSize = font.MeasureString(textureName);
        if (textSize.X <= 0 || textSize.Y <= 0) return;

        var padded = new Vector2(rect.Width - 4, rect.Height - 4);
        if (padded.X <= 0 || padded.Y <= 0) return;

        var scale = System.Math.Min(padded.X / textSize.X, padded.Y / textSize.Y);
        scale = System.Math.Min(scale, 1f); // Never scale up

        var scaledSize = textSize * scale;
        var textPos = new Vector2(
            rect.X + (rect.Width - scaledSize.X) * 0.5f,
            rect.Y + (rect.Height - scaledSize.Y) * 0.5f);

        sb.DrawString(font, textureName, textPos, Color.White, 0f, Vector2.Zero,
            scale, SpriteEffects.None, 0f);
    }
}
