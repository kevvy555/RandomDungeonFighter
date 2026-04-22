using System;
using Microsoft.Xna.Framework;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    /// <summary>
    /// Reusable image display panel with optional title bar header overlay.
    /// Uses ColumnBorder 9-slice for the panel background and optionally adds
    /// a WrapWithHeader-style title bar on top.
    /// Supports click events and an error/status message overlay.
    /// </summary>
    public class ImagePanel
    {
        private Button _panel;
        private Image _image;
        private Label _captionLabel;
        private Label _statusLabel;
        private readonly LabelStyle _captionStyle;
        private readonly LabelStyle _titleStyle;
        private readonly string _title;
        private readonly bool _showTitle;
        private readonly bool _showBorder;

        /// <summary>Raised when the panel is clicked.</summary>
        public event Action OnClicked;

        public ImagePanel(LabelStyle captionStyle, string title = null, LabelStyle titleStyle = null, bool showBorder = true)
        {
            _captionStyle = captionStyle;
            _title = title;
            _showTitle = !string.IsNullOrEmpty(title);
            _titleStyle = titleStyle ?? captionStyle;
            _showBorder = showBorder;
        }

        public Element Build()
        {
            var transparent = new PrimitiveDrawable(new Color(0, 0, 0, 0));
            transparent.MinWidth = 0;
            transparent.MinHeight = 0;
            var buttonStyle = new ButtonStyle(transparent, transparent, transparent);

            _panel = new Button(buttonStyle);
            _panel.Pad(_showTitle ? 35 : 15, 15, 15, 15);

            if (_showBorder)
            {
                var border = UIDrawableManager.GetNineSlice(
                    "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
                if (border != null)
                {
                    border.MinWidth = 0;
                    border.MinHeight = 0;
                    buttonStyle.Up = border;
                    buttonStyle.Down = border;
                    buttonStyle.Over = border;
                    _panel.SetStyle(buttonStyle);
                }
            }

            _panel.OnClicked += _ => OnClicked?.Invoke();

            _image = new Image((Nez.UI.IDrawable)null, Scaling.Fit);
            _image.SetScale(0.5f);
            _panel.Add(_image).SetMinWidth(48).SetMinHeight(48).Center().Expand();
            _panel.Row().SetPadTop(5);

            _captionLabel = new Label("", _captionStyle);
            _panel.Add(_captionLabel).Center();
            _panel.Row().SetPadTop(3);

            _statusLabel = new Label("", _captionStyle);
            _statusLabel.SetVisible(false);
            _panel.Add(_statusLabel).Center();

            if (_showTitle)
            {
                return WrapWithHeader(_panel, _title);
            }

            return _panel;
        }

        public void SetImage(Nez.UI.IDrawable drawable)
        {
            _image?.SetDrawable(drawable);
        }

        public void SetImage(Sprite sprite)
        {
            if (sprite != null)
                _image?.SetDrawable(new SpriteDrawable(sprite));
            else
                _image?.SetDrawable(null);
        }

        public void SetCaption(string text)
        {
            _captionLabel?.SetText(text);
        }

        public void SetImageScale(float scale)
        {
            _image?.SetScale(scale);
        }

        /// <summary>
        /// Shows a status/error message below the caption.
        /// Pass null or empty to hide.
        /// </summary>
        public void SetStatus(string text, Color color)
        {
            if (_statusLabel == null) return;

            if (string.IsNullOrEmpty(text))
            {
                _statusLabel.SetVisible(false);
                _statusLabel.SetText("");
            }
            else
            {
                _statusLabel.SetText(text);
                _statusLabel.SetColor(color);
                _statusLabel.SetVisible(true);
            }
        }

        /// <summary>Clears any status/error message.</summary>
        public void ClearStatus()
        {
            SetStatus(null, Color.White);
        }

        private Stack WrapWithHeader(Table panel, string headerTitle)
        {
            var stack = new Stack();
            stack.Add(panel);

            var headerOverlay = new Table();
            headerOverlay.Top();

            for (var i = 0; i < 8; i++)
                headerOverlay.Add(new Table()).SetExpandX().SetMinHeight(0).SetMaxHeight(0);
            headerOverlay.Row();

            var bg = UIDrawableManager.GetNineSlice(
                "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            bg.MinHeight = 30;

            var headerBar = new Table();
            headerBar.SetBackground(bg);

            var headerLabel = new Label(headerTitle, _titleStyle);
            headerLabel.SetColor(Color.Gold);
            headerBar.Add(headerLabel).Center().Expand();

            headerOverlay.Add(new Table()).SetMinHeight(30);
            headerOverlay.Add(headerBar).SetColspan(6).SetMinHeight(30).SetMaxHeight(30).Fill();
            headerOverlay.Add(new Table()).SetMinHeight(30);

            stack.Add(headerOverlay);

            return stack;
        }
    }
}
