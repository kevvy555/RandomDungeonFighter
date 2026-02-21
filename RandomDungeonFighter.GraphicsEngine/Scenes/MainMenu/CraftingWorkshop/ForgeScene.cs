using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    public class ForgeScene : Scene
    {
        private readonly Action _onBack;
        private Texture2D _backgroundTexture;
        private const int TARGET_WIDTH = 1536;
        private const int TARGET_HEIGHT = 1024;
        private const float ASPECT_RATIO = TARGET_WIDTH / (float)TARGET_HEIGHT;

        public ForgeScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            ClearColor = Color.Black;

            // Load the background texture
            try
            {
                _backgroundTexture = Content.LoadTexture("Images/UI/Forge");
                Debug.Log("Successfully loaded Forge background texture");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load Forge background: {ex.Message}");
            }

            SetupUI();
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            var canvas = uiEntity.AddComponent(new UICanvas());
            canvas.IsFullScreen = true;
            canvas.RenderLayer = 0;

            var stage = canvas.Stage;

            // Set the background image as the table's background
            if (_backgroundTexture != null)
            {
                var bgImage = stage.AddElement(new Image(new Sprite(_backgroundTexture)));
                bgImage.SetScaling(Scaling.Fit); // or Scaling.Cover depending on Nez version
                bgImage.SetAlignment(Align.Center);
                bgImage.FillParent = true;
            }

            var skin = CustomSkinHelper.CreateGameSkin(Content);



            // Create a main container that centers content
            var root = stage.AddElement(new Table());
            root.SetFillParent(true);

           
            // Create a fixed-size table matching the background's native resolution
            var backgroundTable = new Table();

            // Add 25% border padding (relative to the 1536x1024 background)
            var horizontalPadding = TARGET_WIDTH * 0.25f;
            var verticalPadding = TARGET_HEIGHT * 0.25f;
            backgroundTable.Pad(verticalPadding, horizontalPadding, verticalPadding, horizontalPadding);
            backgroundTable.SetSize(TARGET_WIDTH, TARGET_HEIGHT);


            root.Add(backgroundTable).Size(TARGET_WIDTH, TARGET_HEIGHT).Center();


            // Load 9-slice texture for column borders
            NinePatchDrawable columnBorder = null;
            try
            {
                var borderTexture = Content.LoadTexture("Images/UI/Forge9Slice");
                // Adjust these values to match your actual border image thickness
                // Values represent: left, right, top, bottom border sizes in pixels
                columnBorder = new NinePatchDrawable(borderTexture, 108, 108, 92, 92);

                Debug.Log("Successfully loaded Forge9Slice texture");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load Forge9Slice: {ex.Message}");
            }

            // Create the content table with 3 columns
            var contentTable = backgroundTable.Add(new Table()).Expand().Fill().GetElement<Table>();

            // Use fixed widths to prevent 9-slice distortion
            // These widths ensure the borders have enough space to render properly
            var leftRightColumnWidth = 320f;  // Wide enough for 9-slice borders
            var centerColumnWidth = 640f;     // Twice as wide

            // Column 1 - Left column with fixed width
            var column1 = CreateColumn(skin, columnBorder);
            contentTable.Add(column1).Width(leftRightColumnWidth).GrowY().Pad(10);

            // Column 2 - Center column with fixed width
            var column2 = CreateColumn(skin, columnBorder);
            contentTable.Add(column2).Width(centerColumnWidth).GrowY().Pad(10);

            // Column 3 - Right column with fixed width
            var column3 = CreateColumn(skin, columnBorder);
            contentTable.Add(column3).Width(leftRightColumnWidth).GrowY().Pad(10);

            // Add the background table to the container
            // Set it to a fixed size matching the background's aspect ratio
            //mainContainer.SetElement(backgroundTable);
            //mainContainer.FillParent = true;

            // Add back button at the bottom
            var backButtonTable = stage.AddElement(new Table());
            backButtonTable.SetFillParent(true);
            backButtonTable.Bottom();

            var backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 2.0f;
            backButtonStyle.FontScaleY = 2.0f;

            var backButtonCell = backButtonTable.Add(new TextButton("Back to Workshop", backButtonStyle));
            backButtonCell.SetMinWidth(300).SetMinHeight(60).SetPadBottom(20);
            var backButton = backButtonCell.GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += btn => _onBack();
            
            Debug.Log($"ForgeScene UI setup complete. Canvas RenderLayer: {canvas.RenderLayer}");
        }

        private Table CreateColumn(Skin skin, NinePatchDrawable border)
        {
            var column = new Table();
            
            // Apply 9-slice border if available
            if (border != null)
            {
                column.SetBackground(border);
            }
            else
            {
                // Fallback: semi-transparent background to ensure visibility
                var fallbackBg = new PrimitiveDrawable(new Color(0, 0, 0, 180));
                column.SetBackground(fallbackBg);
            }

            // Add padding inside the column
            column.Pad(20);

            // Empty column - no text as requested
            column.Add(new Label(" ", skin)).Expand().Fill();

            return column;
        }
    }
}
