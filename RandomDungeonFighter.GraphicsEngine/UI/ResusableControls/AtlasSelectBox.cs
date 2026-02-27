using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    /// <summary>
    /// A themeable dropdown/select control extending SelectBox&lt;T&gt; with atlas-based nine-slice styling.
    /// Provides consistent visuals via GameSkin and supports optional arrow icon rendering.
    /// Supports placeholder text when no selection has been made.
    /// </summary>
    public class AtlasSelectBox<T> : SelectBox<T> where T : class
    {
        private float _minWidth = 200f;
        private float _minHeight = 22f;

        private string _placeholderText = "Select...";
        private Color _placeholderColor = new(160, 160, 160);
        private bool _showPlaceholder = true;
        private bool _hasUserSelection = false;

        /// <summary>
        /// Creates an AtlasSelectBox with items using a Skin.
        /// </summary>
        public AtlasSelectBox(IEnumerable<T> items, Skin skin) : base(skin)
        {
            EnablePlaceholder();
            SetItems(items);
            SetDefaultMinSize();
        }

        /// <summary>
        /// Creates an AtlasSelectBox with items using a GameSkin.
        /// </summary>
        public AtlasSelectBox(IEnumerable<T> items, GameSkin gameSkin) : base(gameSkin)
        {
            EnablePlaceholder();
            SetItems(items);
            SetDefaultMinSize();
        }

        /// <summary>
        /// Creates an empty AtlasSelectBox using a Skin.
        /// </summary>
        public AtlasSelectBox(Skin skin) : base(skin)
        {
            EnablePlaceholder();
            SetDefaultMinSize();
        }

        /// <summary>
        /// Creates an empty AtlasSelectBox using a GameSkin.
        /// </summary>
        public AtlasSelectBox(GameSkin gameSkin) : base(gameSkin)
        {
            EnablePlaceholder();
            SetDefaultMinSize();
        }

        /// <summary>
        /// Sets minimum dimensions for the control.
        /// </summary>
        public void SetMinSize(float width, float height)
        {
            base.SetSize(width, height);
        }

        /// <summary>
        /// Set default minsize.
        /// </summary>
        public void SetDefaultMinSize()
        {
            SetMinSize(_minWidth, _minHeight);
        }

        /// <summary>
        /// Sets the selected item by value. Marks as having a user selection.
        /// </summary>
        public new void SetSelected(T item)
        {
            _hasUserSelection = true;
            base.SetSelected(item);
        }

        /// <summary>
        /// Sets the selected item by index. Marks as having a user selection.
        /// </summary>
        public new void SetSelectedIndex(int index)
        {
            if (index >= 0 && index < GetItems().Count)
            {
                _hasUserSelection = true;
                base.SetSelected(GetItems()[index]);
            }
        }

        /// <summary>
        /// Clears the current selection and shows the placeholder text.
        /// </summary>
        public void ClearSelection()
        {
            _hasUserSelection = false;
        }

        /// <summary>
        /// Returns true if the user has made an explicit selection.
        /// </summary>
        public bool HasSelection => _hasUserSelection;

        /// <summary>
        /// Replaces all items in the SelectBox.
        /// </summary>
        public new void SetItems(IEnumerable<T> items)
        {
            base.SetItems(items.ToList());
        }

        /// <summary>
        /// Sets the placeholder text shown when no selection is made.
        /// </summary>
        public void SetPlaceholderText(string text)
        {
            _placeholderText = text ?? "";
        }

        /// <summary>
        /// Sets the color of the placeholder text.
        /// </summary>
        public void SetPlaceholderColor(Color color)
        {
            _placeholderColor = color;
        }

        /// <summary>
        /// Enables or disables the placeholder text display.
        /// When disabled, the control behaves like a standard SelectBox (auto-selects first item).
        /// </summary>
        public void SetShowPlaceholder(bool show)
        {
            _showPlaceholder = show;
            if (!show && GetSelected() != null)
                _hasUserSelection = true;
            else if (show)
                _hasUserSelection = false;
        }

        public override void Draw(Batcher batcher, float parentAlpha)
        {
            Validate();

            var style = GetStyle();
            Nez.UI.IDrawable background = style.Background;

            if (IsDisabled() && style.BackgroundDisabled != null)
                background = style.BackgroundDisabled;
            else if (style.BackgroundOpen != null && GetSelection().Items().Count > 0)
                background = style.BackgroundOpen;
            else if (style.BackgroundOver != null)
                background = style.BackgroundOver;

            var color = GetColor();
            color = ColorExt.Create(color, (int)(color.A * parentAlpha));
            float x = GetX();
            float y = GetY();
            float width = GetWidth();
            float height = GetHeight();

            if (background != null)
                background.Draw(batcher, x, y, width, height, color);

            var font = style.Font;
            var selected = GetSelected();
            var showingPlaceholder = _showPlaceholder && !_hasUserSelection;
            var displayText = showingPlaceholder ? _placeholderText : selected?.ToString();

            if (displayText != null)
            {
                var fontColor = showingPlaceholder
                    ? _placeholderColor
                    : (IsDisabled() ? style.DisabledFontColor : style.FontColor);

                if (background != null)
                {
                    width -= background.LeftWidth + background.RightWidth;
                    height -= background.BottomHeight + background.TopHeight;
                    x += background.LeftWidth;
                    y += (int)(height / 2 + background.BottomHeight - font.LineHeight / 2);
                }
                else
                {
                    y += (int)(height / 2 + font.LineHeight / 2);
                }

                displayText = TruncateToFit(font, displayText, width);

                fontColor = ColorExt.Create(fontColor, (int)(fontColor.A * parentAlpha));
                batcher.DrawString(font, displayText, new Vector2(x, y), fontColor);
            }
        }

        private void EnablePlaceholder()
        {
            // When user picks an item from the dropdown, mark as having a selection
            OnChanged += _ => _hasUserSelection = true;
        }

        /// <summary>
        /// Truncates text to fit within the specified width, appending an ellipsis if needed.
        /// </summary>
        private static string TruncateToFit(BitmapFont font, string text, float availableWidth)
        {
            if (font.MeasureString(text).X <= availableWidth)
                return text;

            const string ellipsis = "...";
            var ellipsisWidth = font.MeasureString(ellipsis).X;
            var targetWidth = availableWidth - ellipsisWidth;

            if (targetWidth <= 0)
                return ellipsis;

            for (int i = text.Length - 1; i >= 0; i--)
            {
                if (font.MeasureString(text.Substring(0, i)).X <= targetWidth)
                    return text.Substring(0, i) + ellipsis;
            }

            return ellipsis;
        }

    }
}
