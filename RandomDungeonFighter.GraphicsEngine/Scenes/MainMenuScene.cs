using Microsoft.Xna.Framework;
using Nez;
using Nez.Textures;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Scenes
{
    /// <summary>
    /// Main menu scene using Nez's built-in UI system.
    /// For smooth, non-pixelated text, create a BitmapFont at your desired size using tools like:
    /// - BMFont: https://www.angelcode.com/products/bmfont/
    /// - Hiero: https://github.com/libgdx/libgdx/wiki/Hiero
    /// - ShoeBox: http://renderhjs.net/shoebox/
    /// </summary>
    public class MainMenuScene : BaseScene
    {
        /// <summary>Fixed row height in pixels for each main menu button at design resolution.</summary>
        internal const float ButtonRowHeightPixels = SceneBootstrapPolicy.MainMenuButtonRowHeightPixels;

        private readonly bool _hasSaveGame;
        private readonly Action _continue;
        private readonly Action _startSinglePlayer;
        private readonly Action _startMultiplayer;
        private readonly Action _createSelectCharacter;
        private readonly Action _openSettings;
        private readonly Action _openControlTesting;
        private readonly Action _openGraphicsTester;
        private readonly Action? _openArena;
        private readonly Action _quit;
        private SpriteAtlas _forgeAtlas;

        public MainMenuScene(
            bool hasSaveGame,
            Action continueGame,
            Action startSinglePlayer,
            Action startMultiplayer,
            Action createSelectCharacter,
            Action openSettings,
            Action openControlTesting,
            Action openGraphicsTester,
            Action quit,
            Action? openArena = null)
        {
            _hasSaveGame = hasSaveGame;
            _continue = continueGame;
            _startSinglePlayer = startSinglePlayer;
            _startMultiplayer = startMultiplayer;
            _createSelectCharacter = createSelectCharacter;
            _openSettings = openSettings;
            _openControlTesting = openControlTesting;
            _openGraphicsTester = openGraphicsTester;
            _quit = quit;
            _openArena = openArena;
        }

        public override void OnStart()
        {
            base.OnStart();

            InitializeMenuScene();

            try
            {
                 _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
            }

            // Create the UI
            SetupUI();
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(_forgeAtlas, fontIndex: 0, renderLayer: 999);
            var stage = ui.Stage;
            var buttonStyle = ui.ButtonStyle;

            // Create a table to layout buttons vertically
            var table = stage.AddElement(new Table());
            table.SetFillParent(true); // Fill the entire screen
            table.Center(); // Center the content

            // Add some padding from the top
            table.Top().PadTop(SceneBootstrapPolicy.MainMenuTableTopPaddingPixels);

            var backgroundContainer = new Table();
            backgroundContainer.Pad(SceneBootstrapPolicy.MainMenuPanelInnerPaddingPixels);

            table.Add(backgroundContainer);
            table.Row();

            if (SceneBootstrapPolicy.ShouldShowContinueButton(_hasSaveGame))
            {
                var continueButton = new AtlasTextButton("Continue", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
                continueButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
                continueButton.OnClicked += _ => _continue();
                backgroundContainer.Add(continueButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
                backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);
            }

            var singlePlayerButton = new AtlasTextButton("New Single Player Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            singlePlayerButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            singlePlayerButton.OnClicked += _ => _startSinglePlayer();
            backgroundContainer.Add(singlePlayerButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            var multiplayerButton = new AtlasTextButton("New Multiplayer Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            multiplayerButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            multiplayerButton.OnClicked += _ => _startMultiplayer();
            backgroundContainer.Add(multiplayerButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            var characterButton = new AtlasTextButton("Create/Select Character", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            characterButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            characterButton.OnClicked += _ => _createSelectCharacter();
            backgroundContainer.Add(characterButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            var settingsButton = new AtlasTextButton("Settings", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            settingsButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            settingsButton.OnClicked += _ => _openSettings();
            backgroundContainer.Add(settingsButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            var controlTestingButton = new AtlasTextButton("Control Testing", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            controlTestingButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            controlTestingButton.OnClicked += _ => _openControlTesting();
            backgroundContainer.Add(controlTestingButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            var graphicsTesterButton = new AtlasTextButton("Graphics tester", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            graphicsTesterButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            graphicsTesterButton.OnClicked += _ => _openGraphicsTester();
            backgroundContainer.Add(graphicsTesterButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
            backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);

            if (SceneBootstrapPolicy.ShouldShowArenaButton(_openArena is not null))
            {
                var arenaButton = new AtlasTextButton("Arena", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
                arenaButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
                arenaButton.OnClicked += _ => _openArena();
                backgroundContainer.Add(arenaButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);
                backgroundContainer.Row().SetPadTop(SceneBootstrapPolicy.MainMenuButtonRowGapPixels);
            }

            var quitButton = new AtlasTextButton("Quit", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            quitButton.SetTextPadding(SceneBootstrapPolicy.MainMenuButtonTextPaddingHorizontalPixels, 0f);
            quitButton.OnClicked += _ => _quit();
            backgroundContainer.Add(quitButton).Center().Pad(SceneBootstrapPolicy.MainMenuButtonCellPadPixels).Fill(false);

            // Set button widths and row height to be consistent
            var cells = backgroundContainer.GetCells();
            for (var i = 0; i < cells.Count; i++)
            {
                cells[i].SetMinWidth(SceneBootstrapPolicy.MainMenuButtonMinWidthPixels);
                cells[i].SetMinHeight(ButtonRowHeightPixels);
                cells[i].SetMaxHeight(ButtonRowHeightPixels);
            }
        }
    }
}
