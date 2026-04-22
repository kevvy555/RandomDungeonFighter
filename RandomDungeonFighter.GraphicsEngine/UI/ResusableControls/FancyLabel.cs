using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    /// <summary>
    /// A custom label control with drop shadow effect matching the button styling.
    /// Provides the same visual appearance as AtlasTextButton text but as a standalone label.
    /// </summary>
    public class FancyLabel : Table
    {
        private Label _label;
        private Label _shadowLabel;
        private Stack _stack;
        private Color _fontColor;
        private Color _shadowColor;
        private Vector2 _shadowOffset;

        public FancyLabel(string text, BitmapFont font, Color fontColor, Color shadowColor, Vector2 shadowOffset, bool showBackground = false)
        {
            InitializeLabel(text, font, fontColor, shadowColor, shadowOffset, showBackground);
        }

        public FancyLabel(string text, GameSkin gameSkin, bool showBackground = false)
        {
            var labelStyle = gameSkin.Get<LabelStyle>();
            var font = labelStyle?.Font ?? Nez.UI.Skin.CreateDefaultSkin().Get<LabelStyle>().Font;
            var fontColor = labelStyle?.FontColor ?? Color.White;
            var shadowColor = gameSkin.DefaultShadowColor;
            var shadowOffset = gameSkin.DefaultShadowOffset;

            InitializeLabel(text, font, fontColor, shadowColor, shadowOffset, showBackground);
        }

        private void InitializeLabel(string text, BitmapFont font, Color fontColor, Color shadowColor, Vector2 shadowOffset, bool showBackground = false)
        {
            // Apply 9-slice background if requested
            if (showBackground)
            {
                var bg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
                if (bg != null)
                {
                    bg.MinWidth = 0;
                    bg.MinHeight = 0;
                    SetBackground(bg);
                    Pad(4, 8, 4, 8);
                }
            }

            // Main label
            _label = new Label(text, font);
            _label.GetStyle().FontColor = fontColor;
            _label.SetAlignment(Nez.UI.Align.Center);

            // Shadow label (offset behind main label)
            _shadowLabel = new Label(text, font);
            _shadowLabel.GetStyle().FontColor = shadowColor;
            _shadowLabel.SetAlignment(Nez.UI.Align.Center);

            // Create wrapper tables for each label to control sizing
            var labelTable = new Table();
            labelTable.Add(_label).Expand().Fill();

            var shadowTable = new Table();
            shadowTable.PadLeft((int)shadowOffset.X).PadTop((int)shadowOffset.Y);
            shadowTable.Add(_shadowLabel).Expand().Fill();

            // Stack to layer shadow behind main label
            _stack = new Stack();
            _stack.Add(shadowTable);
            _stack.Add(labelTable);

            // Add stack to this table
            Add(_stack).Expand().Fill();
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

        public FancyLabel SetShowBackground(bool show)
        {
            if (show)
            {
                var bg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
                if (bg != null)
                {
                    bg.MinWidth = 0;
                    bg.MinHeight = 0;
                    SetBackground(bg);
                    Pad(4, 8, 4, 8);
                }
            }
            else
            {
                SetBackground((Nez.UI.IDrawable)null);
                Pad(0);
            }
            InvalidateHierarchy();
            return this;
        }
    }
}
