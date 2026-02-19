using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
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
        private readonly Action _quit;

        public MainMenuScene(
            Action startSinglePlayer,
            Action startMultiplayer,
            Action createSelectCharacter,
            Action openCrafting,
            Action quit)
        {
            _startSinglePlayer = startSinglePlayer;
            _startMultiplayer = startMultiplayer;
            _createSelectCharacter = createSelectCharacter;
            _openCrafting = openCrafting;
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

            // Create a default skin for UI styling
            var skin = Skin.CreateDefaultSkin();

            // Create a custom text button style with larger font
            // Note: Scaling BitmapFont with point filtering creates pixelation.
            // This is acceptable for the retro aesthetic, but for production consider generating a larger BitmapFont.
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

            // Create buttons with larger font and centered text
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

            var quitButton = table.Add(new TextButton("Quit", customButtonStyle)).SetFillX().SetMinHeight(80).GetElement<TextButton>();
            quitButton.GetLabel().SetAlignment(Align.Center);
            quitButton.OnClicked += btn => _quit();

            // Set button widths to be consistent
            table.GetCells()[0].SetMinWidth(600);
            table.GetCells()[1].SetMinWidth(600);
            table.GetCells()[2].SetMinWidth(600);
            table.GetCells()[3].SetMinWidth(600);
            table.GetCells()[4].SetMinWidth(600);
        }
    }
}
