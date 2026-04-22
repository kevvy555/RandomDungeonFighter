using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.ControlTesting
{
    public class ControlTestingScene : BaseScene
    {
        private readonly Action _onBack;
        private readonly Action _onButtonTesting;
        private readonly Action _onSelectBoxTesting;
        private SpriteAtlas _forgeAtlas;

        private UICanvas _canvas;
        private Table _mainTable;
        private Cell _backButtonCell;
        private Cell _buttonTestingCell;
        private Cell _selectBoxTestingCell;

        private readonly List<AtlasTextButton> _menuButtons = new();

        private static readonly Color ButtonTextColor = new(230, 215, 181);
        private static readonly Color ButtonShadowColor = new(46, 30, 3);
        private static readonly Vector2 ShadowOffset = new(3f, 3f);

        public ControlTestingScene(Action onBack, Action onButtonTesting, Action onSelectBoxTesting)
        {
            _onBack = onBack;
            _onButtonTesting = onButtonTesting;
            _onSelectBoxTesting = onSelectBoxTesting;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();
            ClearColor = Color.Black;

            try
            {
                _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
            }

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

                // Title
                var titleStyle = CreateButtonStyle(skin, Fonts.Count > 3 ? Fonts[3] : null);
                var titleLabel = new Label("Control Testing Menu", titleStyle.Font, ButtonTextColor);
                titleLabel.SetFontScale(1.5f);
                _mainTable.Add(titleLabel).Center().Pad(20).Expand();
                _mainTable.Row();

                // Content container
                var contentTable = new Table();
                contentTable.Pad(40);
                _mainTable.Add(contentTable).Expand().Fill();
                _mainTable.Row();

                // Button Testing button
                var buttonTestingStyle = CreateButtonStyle(skin, Fonts.Count > 2 ? Fonts[2] : null);
                var buttonTestingButton = new AtlasTextButton("Button Testing", buttonTestingStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                buttonTestingButton.OnClicked += _ => _onButtonTesting();
                _menuButtons.Add(buttonTestingButton);
                _buttonTestingCell = contentTable.Add(buttonTestingButton).Center().Pad(15).SetMinWidth(400);
                contentTable.Row();

                // SelectBox Testing button
                var selectBoxTestingStyle = CreateButtonStyle(skin, Fonts.Count > 2 ? Fonts[2] : null);
                var selectBoxTestingButton = new AtlasTextButton("SelectBox Testing", selectBoxTestingStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                selectBoxTestingButton.OnClicked += _ => _onSelectBoxTesting();
                _menuButtons.Add(selectBoxTestingButton);
                _selectBoxTestingCell = contentTable.Add(selectBoxTestingButton).Center().Pad(15).SetMinWidth(400);
                contentTable.Row();

                // Back button
                var backStyle = CreateButtonStyle(skin, Fonts.Count > 2 ? Fonts[2] : null);
                var backButton = new AtlasTextButton("Back to Main Menu", backStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                backButton.OnClicked += _ => _onBack();
                _menuButtons.Add(backButton);
                _backButtonCell = contentTable.Add(backButton).Center().Pad(15).SetMinWidth(400);

                stage.AddElement(_mainTable);

                ApplyResponsiveLayout();
            }
            catch (Exception ex)
            {
                Debug.Error($"ControlTestingScene UI setup failed: {ex.Message}\n{ex.StackTrace}");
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
            if (_mainTable == null)
                return;

            var screenWidth = Screen.Width;
            var screenHeight = Screen.Height;
            var padding = Math.Clamp(screenWidth * 0.04f, 40f, 100f);
            var buttonPad = Math.Clamp(screenHeight * 0.015f, 10f, 20f);

            _mainTable.Pad(padding);

            if (_buttonTestingCell != null)
                _buttonTestingCell.Pad(buttonPad);

            if (_selectBoxTestingCell != null)
                _selectBoxTestingCell.Pad(buttonPad);

            if (_backButtonCell != null)
                _backButtonCell.Pad(buttonPad);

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
