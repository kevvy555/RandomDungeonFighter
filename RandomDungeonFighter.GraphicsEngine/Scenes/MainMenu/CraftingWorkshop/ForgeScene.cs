using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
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
        private SpriteAtlas _forgeAtlas;

        private UICanvas _canvas;
        private Image _backgroundImage;
        private Point _lastScreenSize;
        private Table _mainTable;
        private Cell _leftColumnCell;
        private Cell _centerColumnCell;
        private Cell _rightColumnCell;
        private Cell _backButtonCell;

        public ForgeScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Match the scene to the current window size so UI stays within bounds while resizing.
            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);

            ClearColor = Color.Black;

            try
            {
                _backgroundTexture = Content.LoadTexture("Images/UI/Forge");
                Debug.Log("Successfully loaded Forge background texture");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load Forge background: {ex.Message}");
            }

            try
            {
                _forgeAtlas = Content.LoadSpriteAtlas("Content/Images/UI/ForgeAtlas.atlas");
                Debug.Log("Successfully loaded ForgeAtlas");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
            }

            SetupUI();
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = true;
            _canvas.RenderLayer = 0;

            var stage = _canvas.Stage;

            // Background layer - fills entire screen
            if (_backgroundTexture != null)
            {
                _backgroundImage = new Image(new Sprite(_backgroundTexture));
                _backgroundImage.FillParent = true;
                _backgroundImage.SetScaling(Scaling.Fill);
                _backgroundImage.SetAlignment(Align.Center);
                stage.AddElement(_backgroundImage);
            }

            var skin = CustomSkinHelper.CreateGameSkin(Content);

            // Main layout table that fills the screen
            _mainTable = new Table();
            _mainTable.SetFillParent(true);
            _mainTable.Pad(80, 80, 80, 80);  // Padding on all sides including bottom for button

            // Content area - panels that grow to fill available space
            var contentTable = new Table();
            _mainTable.Add(contentTable).Grow();

            var columnBorder = TryLoadColumnBorder();
            var column1 = CreateColumn(skin, columnBorder);
            _leftColumnCell = contentTable.Add(column1).GrowY().Pad(10);

            var column2 = CreateColumn(skin, columnBorder);
            _centerColumnCell = contentTable.Add(column2).GrowY().Pad(10);

            var column3 = CreateColumn(skin, columnBorder);
            _rightColumnCell = contentTable.Add(column3).GrowY().Pad(10);

            // Row break - move to new row for button
            _mainTable.Row();

            // Back button with 9-slice and dedicated space
            var backButtonStyle = CreateAtlasButtonStyle(skin);
            var backButton = new TextButton("Back to Workshop", backButtonStyle);
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += _ => _onBack();
            
            _backButtonCell = _mainTable.Add(backButton).Width(400).Height(80).Center().Pad(20);

            stage.AddElement(_mainTable);

            _lastScreenSize = new Point(Screen.Width, Screen.Height);
            ApplyResponsiveLayout();

            Debug.Log($"ForgeScene UI setup complete. Canvas RenderLayer: {_canvas.RenderLayer}");
        }

        public override void Update()
        {
            base.Update();

            var currentSize = new Point(Screen.Width, Screen.Height);
            if (currentSize != _lastScreenSize)
            {
                _lastScreenSize = currentSize;
                SetDesignResolution(currentSize.X, currentSize.Y, SceneResolutionPolicy.None);
                ApplyResponsiveLayout();
            }
        }

        private NinePatchDrawable TryLoadColumnBorder()
        {
            try
            {
                if (_forgeAtlas == null)
                {
                    Debug.Warn("ForgeAtlas not loaded, using fallback column border");
                    return null;
                }

                var borderSprite = _forgeAtlas.GetSprite("ColumnBorder");
                if (borderSprite == null)
                {
                    Debug.Warn("ColumnBorder sprite not found in ForgeAtlas, using fallback");
                    return null;
                }

                // Create 9-slice from the sprite
                var ninePatch = new NinePatchDrawable(borderSprite, 108, 108, 92, 92);
                Debug.Log("Successfully created NinePatchDrawable from ForgeAtlas");
                return ninePatch;
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load column border from ForgeAtlas: {ex.Message}");
                return null;
            }
        }

        private TextButtonStyle CreateAtlasButtonStyle(Skin skin)
        {
            var buttonStyle = skin.Get<TextButtonStyle>().Clone();

            if (_forgeAtlas != null)
            {
                try
                {
                    var upSprite = _forgeAtlas.GetSprite("NotClickedButton2");
                    var overSprite = _forgeAtlas.GetSprite("ButtonHover2");
                    var downSprite = _forgeAtlas.GetSprite("ClickedButton2");

                    if (upSprite != null)
                    {
                        // Create 9-slice for button background to scale with text
                        // 9-slice format: (sprite, left, right, top, bottom)
                        // These values define the non-scalable edge areas
                        var upNinePatch = new NinePatchDrawable(upSprite, 20, 20, 15, 15);
                        buttonStyle.Up = upNinePatch;
                        Debug.Log("Set up 9-slice sprite for button");
                    }
                    else
                        Debug.Warn("NotClickedButton2 sprite not found in ForgeAtlas");

                    if (overSprite != null)
                    {
                        var overNinePatch = new NinePatchDrawable(overSprite, 20, 20, 15, 15);
                        buttonStyle.Over = overNinePatch;
                        Debug.Log("Set over 9-slice sprite for button");
                    }
                    else
                        Debug.Warn("ButtonHover2 sprite not found in ForgeAtlas");

                    if (downSprite != null)
                    {
                        var downNinePatch = new NinePatchDrawable(downSprite, 20, 20, 15, 15);
                        buttonStyle.Down = downNinePatch;
                        Debug.Log("Set down 9-slice sprite for button");
                    }
                    else
                        Debug.Warn("ClickedButton2 sprite not found in ForgeAtlas");

                    Debug.Log("Successfully created 9-slice button style from ForgeAtlas sprites");
                }
                catch (Exception ex)
                {
                    Debug.Error($"Failed to create button style from ForgeAtlas: {ex.Message}");
                }
            }

            buttonStyle.FontScaleX = 2.0f;
            buttonStyle.FontScaleY = 2.0f;

            return buttonStyle;
        }

        private Table CreateColumn(Skin skin, NinePatchDrawable border)
        {
            var column = new Table();

            if (border != null)
                column.SetBackground(border);
            else
                column.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));

            column.Pad(20);

            // Placeholder content so you can see the panel area
            column.Add(new Label(" ", skin)).Expand().Fill();

            return column;
        }

        private void ApplyResponsiveLayout()
        {
            if (_mainTable == null || _leftColumnCell == null || _centerColumnCell == null || _rightColumnCell == null)
                return;

            var screenWidth = Screen.Width;
            var screenHeight = Screen.Height;
            var padding = Math.Clamp(screenWidth * 0.04f, 20f, 80f);
            var columnPad = Math.Clamp(screenWidth * 0.01f, 6f, 12f);
            var buttonPad = Math.Clamp(screenHeight * 0.02f, 10f, 20f);

            _mainTable.Pad(padding, padding, padding, padding);

            _leftColumnCell.Pad(columnPad);
            _centerColumnCell.Pad(columnPad);
            _rightColumnCell.Pad(columnPad);

            var availableWidth = screenWidth - (padding * 2) - (columnPad * 6);
            if (availableWidth < 0)
                availableWidth = 0;

            var sideWidth = availableWidth * 0.25f;
            var centerWidth = availableWidth * 0.5f;

            _leftColumnCell.Width(sideWidth).GrowX();
            _centerColumnCell.Width(centerWidth).GrowX();
            _rightColumnCell.Width(sideWidth).GrowX();

            if (_backButtonCell != null)
            {
                var buttonWidth = Math.Min(400f, availableWidth);
                var buttonHeight = Math.Min(80f, screenHeight * 0.08f);
                _backButtonCell.Width(buttonWidth).Height(buttonHeight).Pad(buttonPad);
            }

            _mainTable.InvalidateHierarchy();
        }
    }
}