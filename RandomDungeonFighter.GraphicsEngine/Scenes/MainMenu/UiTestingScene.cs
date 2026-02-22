using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;
using System.Collections.Generic;


namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu
{
    public class UiTestingScene : BaseScene
    {
        private readonly Action _onBack;
        private readonly Action _onButtonTesting;
        private SpriteAtlas _forgeAtlas;
        private UICanvas _canvas;
        private Table _mainTable;
        private Cell _centerColumnCell;
        private Cell _backButtonCell;
        private readonly List<AtlasTextButton> _menuButtons = new();

        private static readonly Color ButtonTextColor = new(230, 215, 181);
        private static readonly Color ButtonShadowColor = new(46, 30, 3);
        private static readonly Vector2 ShadowOffset = new(3f, 3f);

        public UiTestingScene(Action onBack, Action onButtonTesting)
        {
            _onBack = onBack;
            _onButtonTesting = onButtonTesting;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();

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
            var ui = CreateMenuUi(_forgeAtlas);
            _canvas = ui.Canvas;
            var stage = ui.Stage;
            var buttonStyle = ui.ButtonStyle;

            _mainTable = new Table();
            _mainTable.SetFillParent(true);
            _mainTable.Pad(80, 80, 80, 80);

            stage.AddElement(_mainTable);

            // Add some padding from the top
            _mainTable.Top().PadTop(150);

            var backgroundContainer = new Table();
            backgroundContainer.Pad(40); // Add padding inside the panel

            _mainTable.Add(backgroundContainer);
            _mainTable.Row();

            var buttonTestingButton = new AtlasTextButton("Button Testing", buttonStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
            buttonTestingButton.OnClicked += _ => _onButtonTesting();
            backgroundContainer.Add(buttonTestingButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var backButton = new AtlasTextButton("Back to Main Menu", buttonStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
            backButton.OnClicked += _ => _onBack();
            backgroundContainer.Add(backButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            // Set button widths to be consistent
            backgroundContainer.GetCells()[0].SetMinWidth(600);
            backgroundContainer.GetCells()[1].SetMinWidth(600);

        }
    }
}
