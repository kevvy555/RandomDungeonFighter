using System;
using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    public class AtlasTextButton : Button
    {
        public bool DebugShadow { get; set; }
        public bool IsPressed => _mouseDown;
        private bool _shadowDebugLogged;

        private readonly Label _label;
        private readonly Label _shadowLabel;
        private readonly Container _labelContainer;
        private readonly Container _shadowContainer;
        private readonly Stack _stack;
        private TextButtonStyle _style;
        private string _text;
        private string _displayText = string.Empty;
        private Color _shadowColor;
        private Vector2 _shadowOffset;
        private Vector2 _pressedOffset = new Vector2(0f, 1f);
        private float _textPaddingX = 24f;
        private float _textPaddingY = 12f;
        private float? _maxWidth;
        private bool _wrapText;
        private bool _ellipsis;
        private bool _pressedVisual;
        private float _pressedScale = 1f;
        private float _baseFontScaleX = 1f;
        private float _baseFontScaleY = 1f;

        public AtlasTextButton(string text, TextButtonStyle style, Color shadowColor, Vector2 shadowOffset,
            bool enableHover = true, bool enableDown = true, bool enableDisabled = true, bool enableChecked = true) : base(style)
        {
            _style = style;
            _text = text ?? string.Empty;
            _shadowColor = shadowColor;
            _shadowOffset = shadowOffset;
            _baseFontScaleX = style.FontScaleX;
            _baseFontScaleY = style.FontScaleY;

            if (!enableHover)
                _style.Over = null;
            if (!enableDown)
                _style.Down = null;
            if (!enableDisabled)
                _style.Disabled = null;
            if (!enableChecked)
            {
                _style.Checked = null;
                _style.CheckedOver = null;
            }

            _label = new Label(_text, style.Font, style.FontColor, style.FontScaleX, style.FontScaleY);
            _label.SetAlignment(Nez.UI.Align.Center);

            _shadowLabel = new Label(_text, style.Font, shadowColor, style.FontScaleX, style.FontScaleY);
            _shadowLabel.SetAlignment(Nez.UI.Align.Center);

            _labelContainer = new Container(_label).SetAlign(Nez.UI.Align.Center).SetFill(true);
            _shadowContainer = new Container(_shadowLabel).SetAlign(Nez.UI.Align.Center).SetFill(true);

            _stack = new Stack();
            _stack.Add(_shadowContainer);
            _stack.Add(_labelContainer);

            Add(_stack).Expand().Fill();

            UpdatePadding();
            UpdateDisplayText();
            //SetSize(PreferredWidth, PreferredHeight);
        }

        public AtlasTextButton(string text, Skin skin, Color shadowColor, Vector2 shadowOffset,
            bool enableHover = true, bool enableDown = true, bool enableDisabled = true, bool enableChecked = true)
            : this(text, skin.Get<TextButtonStyle>(), shadowColor, shadowOffset, enableHover, enableDown, enableDisabled, enableChecked)
        {
        }

        public AtlasTextButton(string text, GameSkin gameSkin,
            bool enableHover = true, bool enableDown = true, bool enableDisabled = true, bool enableChecked = true)
            : this(text, gameSkin.Get<TextButtonStyle>(), gameSkin.DefaultShadowColor, gameSkin.DefaultShadowOffset, enableHover, enableDown, enableDisabled, enableChecked)
        {
        }

        /// <summary>
        /// Sets all button states (Up, Over, Down, Checked, CheckedOver) to have transparent backgrounds
        /// </summary>
        public void SetBackgroundTransparent()
        {
            var transparent = new PrimitiveDrawable(new Color(0, 0, 0, 0));
            _style.Up = transparent;
            _style.Over = transparent;
            _style.Down = transparent;
            _style.Checked = transparent;
            _style.CheckedOver = transparent;
            _style.Disabled = transparent;
        }

        public override float PreferredWidth
        {
            get
            {
                var textSize = GetTextSize();
                var shadowExtraX = Math.Abs(_shadowOffset.X);
                var prefWidth = textSize.X + (_textPaddingX * 2) + shadowExtraX;
                prefWidth = Math.Max(prefWidth, GetMinBackgroundWidth());
                if (_maxWidth.HasValue)
                    prefWidth = Math.Min(prefWidth, _maxWidth.Value);
                return prefWidth;
            }
        }

        public override float PreferredHeight
        {
            get
            {
                var textSize = GetTextSize();
                var shadowExtraY = Math.Abs(_shadowOffset.Y);
                var prefHeight = textSize.Y + (_textPaddingY * 2) + shadowExtraY;
                prefHeight = Math.Max(prefHeight, GetMinBackgroundHeight());
                return prefHeight;
            }
        }

        public AtlasTextButton SetText(string text)
        {
            _text = text ?? string.Empty;
            UpdateDisplayText();
            return this;
        }

        public string GetText()
        {
            return _text;
        }

        public AtlasTextButton SetFont(BitmapFont font)
        {
            _style.Font = font ?? _style.Font;
            UpdateLabelStyles();
            UpdateDisplayText();
            return this;
        }

        public AtlasTextButton SetTextPadding(float x, float y)
        {
            _textPaddingX = Math.Max(0f, x);
            _textPaddingY = Math.Max(0f, y);
            UpdatePadding();
            UpdateDisplayText();
            return this;
        }

        public AtlasTextButton SetShadow(Color color, Vector2 offset)
        {
            _shadowColor = color;
            _shadowOffset = offset;
            _shadowLabel.SetFontColor(color);
            InvalidateHierarchy();
            return this;
        }

        public AtlasTextButton SetPressedOffset(Vector2 offset)
        {
            _pressedOffset = offset;
            UpdatePadding();
            return this;
        }

        public AtlasTextButton SetPressedScale(float scale)
        {
            _pressedScale = Math.Max(0.1f, scale);
            UpdatePressedVisual();
            return this;
        }

        public AtlasTextButton SetMaxWidth(float? maxWidth, bool wrapText = false, bool ellipsis = false)
        {
            _maxWidth = maxWidth > 0 ? maxWidth : null;
            _wrapText = wrapText;
            _ellipsis = ellipsis;
            UpdateDisplayText();
            return this;
        }

        public override void SetStyle(ButtonStyle style)
        {
            base.SetStyle(style);
            _style = (TextButtonStyle)style;
            _baseFontScaleX = _style.FontScaleX;
            _baseFontScaleY = _style.FontScaleY;
            UpdateLabelStyles();
            UpdateDisplayText();
        }

        public new TextButtonStyle GetStyle()
        {
            return _style;
        }

        public override void Draw(Batcher batcher, float parentAlpha)
        {
            UpdatePressedVisual();

            Color? fontColor = null;
            if (_isDisabled && _style.DisabledFontColor.HasValue)
                fontColor = _style.DisabledFontColor;
            else if (_mouseDown && _style.DownFontColor.HasValue)
                fontColor = _style.DownFontColor;
            else if (IsChecked && (!_mouseOver && _style.CheckedFontColor.HasValue || _mouseOver && _style.CheckedOverFontColor.HasValue))
                fontColor = _mouseOver && _style.CheckedOverFontColor.HasValue ? _style.CheckedOverFontColor : _style.CheckedFontColor;
            else if (_mouseOver && _style.OverFontColor.HasValue)
                fontColor = _style.OverFontColor;
            else
                fontColor = _style.FontColor;

            if (fontColor.HasValue)
                _label.GetStyle().FontColor = fontColor.Value;

            _shadowLabel.GetStyle().FontColor = _shadowColor;

            base.Draw(batcher, parentAlpha);

            if (DebugShadow)
            {
                var labelPos = GetPositionInButton(_label);
                var shadowPos = GetPositionInButton(_shadowLabel);
                batcher.DrawHollowRect(labelPos.X, labelPos.Y, _label.GetWidth(), _label.GetHeight(), Color.Cyan);
                batcher.DrawHollowRect(shadowPos.X, shadowPos.Y, _shadowLabel.GetWidth(), _shadowLabel.GetHeight(), Color.Magenta);
            }
        }

        private void UpdateLabelStyles()
        {
            if (_label == null || _shadowLabel == null)
                return;

            var labelStyle = _label.GetStyle();
            labelStyle.Font = _style.Font;
            labelStyle.FontColor = _style.FontColor;
            labelStyle.FontScaleX = _baseFontScaleX;
            labelStyle.FontScaleY = _baseFontScaleY;
            _label.SetStyle(labelStyle);

            var shadowStyle = _shadowLabel.GetStyle();
            shadowStyle.Font = _style.Font;
            shadowStyle.FontColor = _shadowColor;
            shadowStyle.FontScaleX = _baseFontScaleX;
            shadowStyle.FontScaleY = _baseFontScaleY;
            _shadowLabel.SetStyle(shadowStyle);
        }

        private void UpdateDisplayText()
        {
            if (_label == null || _shadowLabel == null || _style?.Font == null)
                return;

            var displayText = _text;

            if (_maxWidth.HasValue)
            {
                var maxTextWidth = Math.Max(0f, _maxWidth.Value - (_textPaddingX * 2));
                var widthInFontUnits = maxTextWidth / Math.Max(0.001f, _baseFontScaleX);

                if (_wrapText)
                    displayText = _style.Font.WrapText(_text, widthInFontUnits);
                else if (_ellipsis)
                    displayText = _style.Font.TruncateText(_text, "...", widthInFontUnits);
            }

            _displayText = displayText;
            _label.SetText(displayText);
            _shadowLabel.SetText(displayText);
            _label.SetWrap(false);
            _shadowLabel.SetWrap(false);
            _label.SetEllipsis(false);
            _shadowLabel.SetEllipsis(false);

            InvalidateHierarchy();
        }

        private void UpdatePadding()
        {
            _labelContainer.SetPad(_textPaddingY, _textPaddingX, _textPaddingY, _textPaddingX);
            _shadowContainer.SetPad(_textPaddingY, _textPaddingX, _textPaddingY, _textPaddingX);
            InvalidateHierarchy();
        }

        public override void Layout()
        {
            base.Layout();

            var pressOffset = _pressedVisual ? _pressedOffset : Vector2.Zero;
            var baseX = _labelContainer.GetX();
            var baseY = _labelContainer.GetY();

            _labelContainer.SetPosition(baseX + pressOffset.X, baseY + pressOffset.Y);
            _shadowContainer.SetPosition(baseX + _shadowOffset.X + pressOffset.X,
                baseY + _shadowOffset.Y + pressOffset.Y);

            if (DebugShadow)
                _shadowLabel.SetFontColor(Color.Magenta);

            if (DebugShadow && !_shadowDebugLogged)
            {
                _shadowDebugLogged = true;
                Debug.Log("AtlasTextButton shadow: text='{0}', label=({1},{2}), shadow=({3},{4}), offset=({5},{6})",
                    _text,
                    baseX,
                    baseY,
                    _shadowLabel.GetX(),
                    _shadowLabel.GetY(),
                    _shadowOffset.X,
                    _shadowOffset.Y);
            }
        }

        private void UpdatePressedVisual()
        {
            var pressed = _mouseDown;
            if (pressed == _pressedVisual)
                return;

            _pressedVisual = pressed;
            UpdatePadding();

            var scale = _pressedVisual ? _pressedScale : 1f;
            var labelStyle = _label.GetStyle();
            labelStyle.FontScaleX = _baseFontScaleX * scale;
            labelStyle.FontScaleY = _baseFontScaleY * scale;
            _label.SetStyle(labelStyle);

            var shadowStyle = _shadowLabel.GetStyle();
            shadowStyle.FontScaleX = _baseFontScaleX * scale;
            shadowStyle.FontScaleY = _baseFontScaleY * scale;
            _shadowLabel.SetStyle(shadowStyle);
        }

        private Vector2 GetPositionInButton(Element element)
        {
            var pos = new Vector2(element.GetX(), element.GetY());
            var parent = element.GetParent();
            while (parent != null && parent != this)
            {
                pos.X += parent.GetX();
                pos.Y += parent.GetY();
                parent = parent.GetParent();
            }

            pos.X += GetX();
            pos.Y += GetY();
            return pos;
        }

        private Vector2 GetTextSize()
        {
            if (_style?.Font == null)
                return Vector2.Zero;

            var size = _style.Font.MeasureString(_displayText ?? _text);
            return new Vector2(size.X * _baseFontScaleX, size.Y * _baseFontScaleY);
        }

        private float GetMinBackgroundWidth()
        {
            var min = 0f;
            min = Math.Max(min, _style?.Up?.MinWidth ?? 0f);
            min = Math.Max(min, _style?.Down?.MinWidth ?? 0f);
            min = Math.Max(min, _style?.Over?.MinWidth ?? 0f);
            min = Math.Max(min, _style?.Checked?.MinWidth ?? 0f);
            min = Math.Max(min, _style?.Disabled?.MinWidth ?? 0f);
            return min;
        }

        private float GetMinBackgroundHeight()
        {
            var min = 0f;
            min = Math.Max(min, _style?.Up?.MinHeight ?? 0f);
            min = Math.Max(min, _style?.Down?.MinHeight ?? 0f);
            min = Math.Max(min, _style?.Over?.MinHeight ?? 0f);
            min = Math.Max(min, _style?.Checked?.MinHeight ?? 0f);
            min = Math.Max(min, _style?.Disabled?.MinHeight ?? 0f);
            return min;
        }
    }
}
