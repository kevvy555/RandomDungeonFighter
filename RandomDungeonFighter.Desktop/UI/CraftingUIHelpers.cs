using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.Desktop.UI
{
    /// <summary>
    /// Helper for drawing colored UI elements in crafting screens.
    /// </summary>
    public static class CraftingUIHelpers
    {
        private static Texture2D? _pixel;

        public static void DrawButton(
            SpriteBatch spriteBatch, 
            Rectangle rect, 
            string text, 
            SpriteFont font, 
            Color bgColor,
            Color? textColor = null)
        {
            EnsurePixel(spriteBatch.GraphicsDevice);

            if (_pixel != null)
            {
                // Background
                spriteBatch.Draw(_pixel, rect, bgColor);
                
                // Border
                var borderColor = Color.White * 0.5f;
                spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 1), borderColor);
                spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), borderColor);
                spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, 1, rect.Height), borderColor);
                spriteBatch.Draw(_pixel, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), borderColor);
            }

            // Text
            if (!string.IsNullOrEmpty(text))
            {
                var textSize = font.MeasureString(text);
                var textPos = new Vector2(
                    rect.X + (rect.Width - textSize.X) * 0.5f,
                    rect.Y + (rect.Height - textSize.Y) * 0.5f);
                spriteBatch.DrawString(font, text, textPos, textColor ?? Color.White);
            }
        }

        /// <summary>
        /// Draws a rotated rectangle with the specified color.
        /// </summary>
        public static void DrawRotatedRectangle(
            SpriteBatch spriteBatch,
            Vector2 position,
            float width,
            float height,
            float rotationDegrees,
            Color color)
        {
            EnsurePixel(spriteBatch.GraphicsDevice);

            if (_pixel == null) return;

            var rotationRadians = MathHelper.ToRadians(rotationDegrees);
            var origin = new Vector2(0.5f, 0.5f); // Center origin
            var scale = new Vector2(width, height);

            spriteBatch.Draw(
                texture: _pixel,
                position: position,
                sourceRectangle: null,
                color: color,
                rotation: rotationRadians,
                origin: origin,
                scale: scale,
                effects: SpriteEffects.None,
                layerDepth: 0f);
        }

        private static void EnsurePixel(GraphicsDevice graphicsDevice)
        {
            if (_pixel != null)
                return;

            _pixel = new Texture2D(graphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }
    }
}
