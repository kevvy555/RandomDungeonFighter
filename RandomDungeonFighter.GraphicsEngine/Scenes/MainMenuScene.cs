using Microsoft.Xna.Framework;
using Nez;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes
{
    /// <summary>
    /// Main menu scene using Nez's built-in UI system.
    /// For smooth, non-pixelated text, create a BitmapFont at your desired size using tools like:
    /// - BMFont: https://www.angelcode.com/products/bmfont/
    /// - Hiero: https://github.com/libgdx/libgdx/wiki/Hiero
    /// - ShoeBox: http://renderhjs.net/shoebox/
    /// </summary>
    public class MainMenuScene : Scene
    {
        private readonly Action _startSinglePlayer;
        private readonly Action _startMultiplayer;
        private readonly Action _createSelectCharacter;
        private readonly Action _openCrafting;
        private readonly Action _openSettings;
        private readonly Action _quit;

        public MainMenuScene(
            Action startSinglePlayer,
            Action startMultiplayer,
            Action createSelectCharacter,
            Action openCrafting,
            Action openSettings,
            Action quit)
        {
            _startSinglePlayer = startSinglePlayer;
            _startMultiplayer = startMultiplayer;
            _createSelectCharacter = createSelectCharacter;
            _openCrafting = openCrafting;
            _openSettings = openSettings;
            _quit = quit;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Set background color
            ClearColor = new Color(45, 45, 48);

            // Create the UI
            SetupUI();
        }

        private void SetupUI()
        {
            // Create a UI entity
            var uiEntity = CreateEntity("ui");

            // Add UICanvas component
            var canvas = uiEntity.AddComponent(new UICanvas());
            canvas.IsFullScreen = true;
            canvas.RenderLayer = 999; // Render on top

            // Get the Stage (UI root)
            var stage = canvas.Stage;

            // Create skin with bitmap font applied to all UI elements
            var skin = CustomSkinHelper.CreateGameSkin(Content);

            // Create a custom text button style with larger font
            var defaultStyle = skin.Get<TextButtonStyle>();
            var customButtonStyle = defaultStyle.Clone();
            customButtonStyle.FontScaleX = 3.0f;  // 3x scale for readability
            customButtonStyle.FontScaleY = 3.0f;

            // Create a table to layout buttons vertically
            var table = stage.AddElement(new Table());
            table.SetFillParent(true); // Fill the entire screen
            table.Center(); // Center the content

            // Add some padding from the top
            table.Top().PadTop(150);

            // Load and apply background image using Nez's built-in 9-slice support
            try
            {
                var bgTexture = Content.LoadTexture("UI Mocks/9SliceBackground");
                
                // Use Nez's built-in NinePatchDrawable
                // Constructor: NinePatchDrawable(Texture2D texture, int left, int right, int top, int bottom)
                // The slice sizes (16 pixels) define which parts of the image stretch and which stay fixed
                var bgDrawable = new NinePatchDrawable(bgTexture, 120, 120, 120, 120);
                
                // Create a container with the 9-slice background
                var backgroundContainer = new Table();
                backgroundContainer.SetBackground(bgDrawable);
                backgroundContainer.Pad(40); // Add padding inside the panel
                
                // Add the container to the main table
                table.Add(backgroundContainer);
                table.Row();
                
                // Now add buttons to the background container instead
                var singlePlayerButton = backgroundContainer.Add(new TextButton("Single Player", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                singlePlayerButton.GetLabel().SetAlignment(Align.Center);
                singlePlayerButton.OnClicked += btn => _startSinglePlayer();
                backgroundContainer.Row().SetPadTop(15);

                var multiplayerButton = backgroundContainer.Add(new TextButton("Multiplayer", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                multiplayerButton.GetLabel().SetAlignment(Align.Center);
                multiplayerButton.OnClicked += btn => _startMultiplayer();
                backgroundContainer.Row().SetPadTop(15);

                var characterButton = backgroundContainer.Add(new TextButton("Create/Select Character", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                characterButton.GetLabel().SetAlignment(Align.Center);
                characterButton.OnClicked += btn => _createSelectCharacter();
                backgroundContainer.Row().SetPadTop(15);

                var craftingButton = backgroundContainer.Add(new TextButton("Crafting Workshop", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                craftingButton.GetLabel().SetAlignment(Align.Center);
                craftingButton.OnClicked += btn => _openCrafting();
                backgroundContainer.Row().SetPadTop(15);

                var settingsButton = backgroundContainer.Add(new TextButton("Settings", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                settingsButton.GetLabel().SetAlignment(Align.Center);
                settingsButton.OnClicked += btn => _openSettings();
                backgroundContainer.Row().SetPadTop(15);

                var quitButton = backgroundContainer.Add(new TextButton("Quit", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                quitButton.GetLabel().SetAlignment(Align.Center);
                quitButton.OnClicked += btn => _quit();

                // Set button widths to be consistent
                backgroundContainer.GetCells()[0].SetMinWidth(600);
                backgroundContainer.GetCells()[1].SetMinWidth(600);
                backgroundContainer.GetCells()[2].SetMinWidth(600);
                backgroundContainer.GetCells()[3].SetMinWidth(600);
                backgroundContainer.GetCells()[4].SetMinWidth(600);
                backgroundContainer.GetCells()[5].SetMinWidth(600);
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load background: {ex.Message}");
                
                // Fallback: Create buttons without background panel
                var singlePlayerButton = table.Add(new TextButton("Single Player", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                singlePlayerButton.GetLabel().SetAlignment(Align.Center);
                singlePlayerButton.OnClicked += btn => _startSinglePlayer();
                table.Row().SetPadTop(15);

                var multiplayerButton = table.Add(new TextButton("Multiplayer", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                multiplayerButton.GetLabel().SetAlignment(Align.Center);
                multiplayerButton.OnClicked += btn => _startMultiplayer();
                table.Row().SetPadTop(15);

                var characterButton = table.Add(new TextButton("Create/Select Character", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                characterButton.GetLabel().SetAlignment(Align.Center);
                characterButton.OnClicked += btn => _createSelectCharacter();
                table.Row().SetPadTop(15);

                var craftingButton = table.Add(new TextButton("Crafting Workshop", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                craftingButton.GetLabel().SetAlignment(Align.Center);
                craftingButton.OnClicked += btn => _openCrafting();
                table.Row().SetPadTop(15);

                var settingsButton = table.Add(new TextButton("Settings", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                settingsButton.GetLabel().SetAlignment(Align.Center);
                settingsButton.OnClicked += btn => _openSettings();
                table.Row().SetPadTop(15);

                var quitButton = table.Add(new TextButton("Quit", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
                quitButton.GetLabel().SetAlignment(Align.Center);
                quitButton.OnClicked += btn => _quit();

                // Set button widths to be consistent
                table.GetCells()[0].SetMinWidth(600);
                table.GetCells()[1].SetMinWidth(600);
                table.GetCells()[2].SetMinWidth(600);
                table.GetCells()[3].SetMinWidth(600);
                table.GetCells()[4].SetMinWidth(600);
                table.GetCells()[5].SetMinWidth(600);
            }
        }
    }
}
