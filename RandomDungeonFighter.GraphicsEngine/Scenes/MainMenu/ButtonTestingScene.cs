using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu
{
    public class ButtonTestingScene : BaseScene
    {
        private readonly Action _onBack;
        private SpriteAtlas _forgeAtlas;

        private UICanvas _canvas;
        private Table _mainTable;
        private Cell _leftColumnCell;
        private Cell _centerColumnCell;
        private Cell _rightColumnCell;
        private Cell _backButtonCell;

        private readonly List<AtlasTextButton> _testButtons = new();

        private static readonly Color ButtonTextColor = new(230, 215, 181);
        private static readonly Color ButtonShadowColor = new(46, 30, 3);
        private static readonly Vector2 ShadowOffset = new(3f, 3f);

        public ButtonTestingScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();
            ClearColor = Color.Black;

            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            SetupUI();
        }

        private void SetupUI()
        {
            try
            {
                var ui = CreateMenuUi(_forgeAtlas);
                _canvas = ui.Canvas;
                var stage = ui.Stage;
                var skin = ui.Skin;

                _mainTable = new Table();
                _mainTable.SetFillParent(true);
                _mainTable.Pad(80, 80, 80, 80);
                _mainTable.DebugCell();

                var contentTable = new Table();
                _mainTable.Add(contentTable).Grow();

                var centerContent = new Table();
                centerContent.Top();
                _centerColumnCell = contentTable.Add(centerContent).Grow().Pad(10);

                PopulateButtonSamples(centerContent, skin);

                _mainTable.Row();

                var backStyle = CreateButtonStyle(skin, Fonts.Count > 0 ? Fonts[0] : null);
                var backButton = new AtlasTextButton("Back to UI Testing", backStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                backButton.OnClicked += _ => _onBack();
                _testButtons.Add(backButton);
                _backButtonCell = _mainTable.Add(backButton).Center().Pad(20).Fill(false);

                stage.AddElement(_mainTable);

                ApplyResponsiveLayout();
            }
            catch (Exception ex)
            {
                Debug.Error($"ButtonTestingScene UI setup failed: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void PopulateButtonSamples(Table centerContent, Skin skin)
        {
            var sampleText = new[]
            {
                "Short",
                "Medium Length",
                "A much longer button label to test sizing",
                "Disabled Button",
                "Checked Button",
                "Fancy Font Button"
            };

            var fontIndex = 0;
            for (var i = 0; i < sampleText.Length; i++)
            {
                var font = Fonts.Count > 0 ? Fonts[Math.Min(fontIndex, Fonts.Count - 1)] : null;
                var style = CreateButtonStyle(skin, font);
                var button = new AtlasTextButton(sampleText[i], style, ButtonShadowColor, ShadowOffset);
                button.SetPressedOffset(new Vector2(1f, 1f));

                if (sampleText[i].Contains("Disabled"))
                    button.SetDisabled(true);

                if (sampleText[i].Contains("Checked"))
                    button.IsChecked = true;

                _testButtons.Add(button);
                centerContent.Add(button).Center().Pad(10).Fill(false);
                centerContent.Row();

                fontIndex++;
            }
        }

        public override void Update()
        {
            base.Update();

            ApplyDesignResolution();
            ApplyResponsiveLayout();
        }

        private void ApplyResponsiveLayout()
        {
            if (_mainTable == null || _centerColumnCell == null)
                return;

            var metrics = ApplyBaseLayout(_mainTable, _centerColumnCell);

            if (_backButtonCell != null && _testButtons.Count > 0)
                _backButtonCell.Pad(metrics.ButtonPad);

            _mainTable.InvalidateHierarchy();
        }

        private TextButtonStyle CreateButtonStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<TextButtonStyle>().Clone();
            style.Font = font;
            return style;
        }
    }
}
