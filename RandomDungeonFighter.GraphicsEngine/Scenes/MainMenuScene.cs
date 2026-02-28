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
        private readonly Action _startSinglePlayer;
        private readonly Action _startMultiplayer;
        private readonly Action _createSelectCharacter;
        private readonly Action _openCrafting;
        private readonly Action _openSettings;
        private readonly Action _openControlTesting;
        private readonly Action _saveGame;
        private readonly Action _quit;
        private SpriteAtlas _forgeAtlas;

        public MainMenuScene(
            Action startSinglePlayer,
            Action startMultiplayer,
            Action createSelectCharacter,
            Action openCrafting,
            Action openSettings,
            Action openControlTesting,
            Action saveGame,
            Action quit)
        {
            _startSinglePlayer = startSinglePlayer;
            _startMultiplayer = startMultiplayer;
            _createSelectCharacter = createSelectCharacter;
            _openCrafting = openCrafting;
            _openSettings = openSettings;
            _openControlTesting = openControlTesting;
            _saveGame = saveGame;
            _quit = quit;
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

            // Create the UI
            SetupUI();
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(_forgeAtlas, fontIndex: 2, renderLayer: 999);
            var stage = ui.Stage;
            var buttonStyle = ui.ButtonStyle;

            // Create a table to layout buttons vertically
            var table = stage.AddElement(new Table());
            table.SetFillParent(true); // Fill the entire screen
            table.Center(); // Center the content

            // Add some padding from the top
            table.Top().PadTop(150);

            var backgroundContainer = new Table();
            backgroundContainer.Pad(40); // Add padding inside the panel

            table.Add(backgroundContainer);
            table.Row();

            // Now add buttons to the background container instead
            var singlePlayerButton = new AtlasTextButton("Single Player", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            singlePlayerButton.OnClicked += _ => _startSinglePlayer();
            backgroundContainer.Add(singlePlayerButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var multiplayerButton = new AtlasTextButton("Multiplayer", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            multiplayerButton.OnClicked += _ => _startMultiplayer();
            backgroundContainer.Add(multiplayerButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var characterButton = new AtlasTextButton("Create/Select Character", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            characterButton.OnClicked += _ => _createSelectCharacter();
            backgroundContainer.Add(characterButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var craftingButton = new AtlasTextButton("Crafting Workshop", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            craftingButton.OnClicked += _ => _openCrafting();
            backgroundContainer.Add(craftingButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var settingsButton = new AtlasTextButton("Settings", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            settingsButton.OnClicked += _ => _openSettings();
            backgroundContainer.Add(settingsButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var controlTestingButton = new AtlasTextButton("Control Testing", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            controlTestingButton.OnClicked += _ => _openControlTesting();
            backgroundContainer.Add(controlTestingButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var saveGameButton = new AtlasTextButton("Save Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            saveGameButton.OnClicked += _ => _saveGame();
            backgroundContainer.Add(saveGameButton).Center().Pad(10).Fill(false);
            backgroundContainer.Row().SetPadTop(15);

            var quitButton = new AtlasTextButton("Quit", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            quitButton.OnClicked += _ => _quit();
            backgroundContainer.Add(quitButton).Center().Pad(10).Fill(false);

            // Set button widths to be consistent
            var cells = backgroundContainer.GetCells();
            for (var i = 0; i < cells.Count; i++)
                cells[i].SetMinWidth(600);
        }
    }
}
