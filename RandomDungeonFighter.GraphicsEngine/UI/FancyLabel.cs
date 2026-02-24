using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.UI
{
    /// <summary>
    /// A custom label control with drop shadow effect matching the button styling.
    /// Provides the same visual appearance as AtlasTextButton text but as a standalone label.
    /// </summary>
    public class FancyLabel : Table
    {
        private readonly Label _label;
        private readonly Label _shadowLabel;
        private Color _fontColor;
        private Color _shadowColor;
        private Vector2 _shadowOffset;

        public FancyLabel(string text, BitmapFont font, Color fontColor, Color shadowColor, Vector2 shadowOffset)
        {
            _fontColor = fontColor;
            _shadowColor = shadowColor;
            _shadowOffset = shadowOffset;

            // Main label
            _label = new Label(text, font, fontColor);
            _label.SetAlignment(Nez.UI.Align.Center);

            // Shadow label (offset behind main label)
            _shadowLabel = new Label(text, font, shadowColor);
            _shadowLabel.SetAlignment(Nez.UI.Align.Center);

            // Stack to layer shadow behind main label
            var stack = new Stack();
            stack.Add(_shadowLabel);
            stack.Add(_label);

            Add(stack).Expand().Fill();
        }

        public FancyLabel SetText(string text)
        {
            _label.SetText(text);
            _shadowLabel.SetText(text);
            return this;
        }

        public string GetText()
        {
            return _label.GetText();
        }

        public FancyLabel SetFont(BitmapFont font)
        {
            var labelStyle = _label.GetStyle();
            labelStyle.Font = font;
            _label.SetStyle(labelStyle);

            var shadowStyle = _shadowLabel.GetStyle();
            shadowStyle.Font = font;
            _shadowLabel.SetStyle(shadowStyle);
            
            InvalidateHierarchy();
            return this;
        }

        public FancyLabel SetFontColor(Color color)
        {
            _fontColor = color;
            var labelStyle = _label.GetStyle();
            labelStyle.FontColor = color;
            _label.SetStyle(labelStyle);
            InvalidateHierarchy();
            return this;
        }

        public FancyLabel SetShadow(Color shadowColor, Vector2 shadowOffset)
        {
            _shadowColor = shadowColor;
            _shadowOffset = shadowOffset;
            
            var shadowStyle = _shadowLabel.GetStyle();
            shadowStyle.FontColor = shadowColor;
            _shadowLabel.SetStyle(shadowStyle);
            
            InvalidateHierarchy();
            return this;
        }

        public FancyLabel SetFontScale(float scaleX, float scaleY)
        {
            var labelStyle = _label.GetStyle();
            labelStyle.FontScaleX = scaleX;
            labelStyle.FontScaleY = scaleY;
            _label.SetStyle(labelStyle);

            var shadowStyle = _shadowLabel.GetStyle();
            shadowStyle.FontScaleX = scaleX;
            shadowStyle.FontScaleY = scaleY;
            _shadowLabel.SetStyle(shadowStyle);
            
            InvalidateHierarchy();
            return this;
        }

        public FancyLabel SetFontScale(float scale)
        {
            return SetFontScale(scale, scale);
        }

        public Color GetFontColor()
        {
            return _fontColor;
        }

        public Color GetShadowColor()
        {
            return _shadowColor;
        }

        public Vector2 GetShadowOffset()
        {
            return _shadowOffset;
        }
    }
}
