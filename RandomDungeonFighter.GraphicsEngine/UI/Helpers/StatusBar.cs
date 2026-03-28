using System;
using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.UI.Helpers
{
    /// <summary>
    /// A horizontal resource bar with background, fill, optional label, and flash support.
    /// Designed for Stamina, Lifeforce, Encumbrance, Essence, and weapon condition bars.
    /// </summary>
    public sealed class StatusBar : Element
    {
        private const float DefaultWidth = 300f;
        private const float DefaultHeight = 15f;
        private const float FlashSpeed = 5f; // flashes per second

        private float _value;     // 0..1
        private float _maxValue = 1f;
        private Color _fillColor;
        private Color _backgroundColor = new Color(40, 40, 40, 200);
        private Color _borderColor = new Color(80, 80, 80, 255);
        private string _label = "";
        private bool _flashing;
        private Color? _flashColor;
        private float _flashTimer;
        private LabelStyle _labelStyle;
        private bool _showLabel = true;
        private float _barWidth;
        private float _barHeight;

        public override float PreferredWidth => _barWidth;
        public override float PreferredHeight => _barHeight;

        public StatusBar(float barWidth, float barHeight, Color fillColor, LabelStyle labelStyle)
        {
            _barWidth = barWidth;
            _barHeight = barHeight;
            _fillColor = fillColor;
            _labelStyle = labelStyle;
        }

        public StatusBar(Color fillColor, LabelStyle labelStyle)
            : this(DefaultWidth, DefaultHeight, fillColor, labelStyle)
        {
        }

        /// <summary>
        /// Sets the bar fill ratio (0.0 to 1.0).
        /// </summary>
        public StatusBar SetValue(float ratio)
        {
            _value = MathHelper.Clamp(ratio, 0f, 1f);
            return this;
        }

        /// <summary>
        /// Sets whether the bar should flash (e.g. low resource warning).
        /// </summary>
        public StatusBar SetFlashing(bool flashing, Color? flashColor = null)
        {
            _flashing = flashing;
            _flashColor = flashColor;
            return this;
        }

        /// <summary>
        /// Sets the fill colour of the bar.
        /// </summary>
        public StatusBar SetFillColor(Color color)
        {
            _fillColor = color;
            return this;
        }

        /// <summary>
        /// Sets the text label displayed on/beside the bar.
        /// </summary>
        public StatusBar SetLabel(string label)
        {
            _label = label ?? "";
            return this;
        }

        /// <summary>
        /// Sets whether the text label is visible.
        /// </summary>
        public StatusBar SetShowLabel(bool show)
        {
            _showLabel = show;
            return this;
        }

        public override void Draw(Batcher batcher, float parentAlpha)
        {
            Validate();

            var barX = x;
            var barY = y;
            var barW = width;
            var barH = height;

            var alpha = (int)(color.A * parentAlpha);

            // Background
            var bgColor = ColorExt.Create(_backgroundColor, (int)(_backgroundColor.A * parentAlpha));
            batcher.DrawRect(barX, barY, barW, barH, bgColor);

            // Fill
            var fillW = barW * _value;
            if (fillW > 0)
            {
                var fill = _fillColor;

                // Flash effect: alternate between fill colour and flash colour
                if (_flashing)
                {
                    _flashTimer += Time.DeltaTime * FlashSpeed;
                    var flashPhase = (MathF.Sin(_flashTimer * MathF.PI * 2f) + 1f) * 0.5f;
                    var target = _flashColor ?? new Color(255, 255, 255, 180);
                    fill = Color.Lerp(fill, target, flashPhase * 0.7f);
                }
                else
                {
                    _flashTimer = 0f;
                }

                var fillColor = ColorExt.Create(fill, alpha);
                batcher.DrawRect(barX + 1, barY + 1, fillW - 2, barH - 2, fillColor);
            }
            else if (_flashing)
            {
                // Fully depleted + flashing: pulse the whole bar with flash colour
                _flashTimer += Time.DeltaTime * FlashSpeed;
                var flashPhase = (MathF.Sin(_flashTimer * MathF.PI * 2f) + 1f) * 0.5f;
                var target = _flashColor ?? Color.Red;
                var flashFill = Color.Lerp(Color.Transparent, target, flashPhase * 0.5f);
                batcher.DrawRect(barX + 1, barY + 1, barW - 2, barH - 2, flashFill);
            }

            // Border
            var borderAlpha = ColorExt.Create(_borderColor, (int)(_borderColor.A * parentAlpha));
            batcher.DrawHollowRect(barX, barY, barW, barH, borderAlpha);

            // Label with drop shadow
            if (_showLabel && !string.IsNullOrEmpty(_label) && _labelStyle?.Font != null)
            {
                var font = _labelStyle.Font;
                var textSize = font.MeasureString(_label);
                var textX = barX - textSize.X - 6;
                var textY = barY + (barH - textSize.Y) * 0.5f;

                // Shadow pass
                var shadowColor = ColorExt.Create(new Color(46, 30, 3), (int)(200 * parentAlpha));
                batcher.DrawString(font, _label, new Vector2(textX + 2f, textY + 2f), shadowColor);

                // Main text
                var textColor = ColorExt.Create(Color.LightGray, alpha);
                batcher.DrawString(font, _label, new Vector2(textX, textY), textColor);
            }
        }
    }
}
