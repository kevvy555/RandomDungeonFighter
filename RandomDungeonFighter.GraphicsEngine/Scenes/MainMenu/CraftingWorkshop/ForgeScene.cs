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

        public ForgeScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Use Nez's design resolution for consistent scaling across all resolutions
            SetDesignResolution(1920, 1080, SceneResolutionPolicy.ShowAllPixelPerfect);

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

            // Background layer
            var bgRoot = stage.AddElement(new Table());
            bgRoot.SetFillParent(true);

            if (_backgroundTexture != null)
            {
                var bgImage = new Image(new Sprite(_backgroundTexture));
                bgImage.SetScaling(Scaling.Fit);
                bgImage.SetAlignment(Align.Center);
                bgRoot.Add(bgImage).Grow();
            }

            var skin = CustomSkinHelper.CreateGameSkin(Content);

            // Main content table
            var contentTable = new Table();
            contentTable.SetFillParent(true);
            contentTable.Pad(80, 80, 110, 80);

            stage.AddElement(contentTable);

            var leftRightColumnWidth = 360f;
            var centerColumnWidth = 720f;

            var columnBorder = TryLoadColumnBorder();
            var column1 = CreateColumn(skin, columnBorder);
            contentTable.Add(column1).Width(leftRightColumnWidth).GrowY().Pad(10);

            var column2 = CreateColumn(skin, columnBorder);
            contentTable.Add(column2).Width(centerColumnWidth).GrowY().Pad(10);

            var column3 = CreateColumn(skin, columnBorder);
            contentTable.Add(column3).Width(leftRightColumnWidth).GrowY().Pad(10);

            // Back button with atlas sprites
            var backBar = stage.AddElement(new Table());
            backBar.SetFillParent(true);
            backBar.Bottom().PadBottom(30);

            var backButtonStyle = CreateAtlasButtonStyle(skin);
            var backButtonCell = backBar.Add(new TextButton("Back to Workshop", backButtonStyle));
            backButtonCell.SetMinWidth(320).SetMinHeight(70);

            var backButton = backButtonCell.GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += _ => _onBack();

            Debug.Log($"ForgeScene UI setup complete. Canvas RenderLayer: {_canvas.RenderLayer}");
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
                        buttonStyle.Up = new SpriteDrawable(upSprite);
                        Debug.Log("Set up sprite for button");
                    }
                    else
                        Debug.Warn("NotClickedButton2 sprite not found in ForgeAtlas");

                    if (overSprite != null)
                    {
                        buttonStyle.Over = new SpriteDrawable(overSprite);
                        Debug.Log("Set over sprite for button");
                    }
                    else
                        Debug.Warn("ButtonHover2 sprite not found in ForgeAtlas");

                    if (downSprite != null)
                    {
                        buttonStyle.Down = new SpriteDrawable(downSprite);
                        Debug.Log("Set down sprite for button");
                    }
                    else
                        Debug.Warn("ClickedButton2 sprite not found in ForgeAtlas");

                    Debug.Log("Successfully created button style from ForgeAtlas sprites");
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
    }
}