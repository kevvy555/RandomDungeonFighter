using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using Nez.BitmapFonts;
using System;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop
{
    public class ForgeScene : BaseScene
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
        private BitmapFont _buttonFont;
        private TextButtonStyle _backButtonStyle;
        private AtlasTextButton _backButton;
        private const string BackButtonText = "Back to Workshop";
        private static readonly Color ForgeShadow = new Color(46, 30, 3);
        private static readonly Vector2 ShadowOffset = new Vector2(3f, 3f);

        public ForgeScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Match the scene to the current window size so UI stays within bounds while resizing.
            InitializeMenuScene();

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
                _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
                Debug.Log("Successfully loaded ForgeAtlas");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
            }
            
            try
            {
                _buttonFont = Content.LoadBitmapFont("Content/Fonts/CormorantBold_36.fnt");
                Debug.Log("Successfully loaded CormorantBold_36 font");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load CormorantBold_36 font: {ex.Message}");
            }

            SetupUI();
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(_forgeAtlas);
            _canvas = ui.Canvas;
            var stage = ui.Stage;
            var skin = ui.Skin;

            // Background layer - fills entire screen
            if (_backgroundTexture != null)
            {
                _backgroundImage = new Image(new Sprite(_backgroundTexture));
                _backgroundImage.FillParent = true;
                _backgroundImage.SetScaling(Scaling.Fill);
                _backgroundImage.SetAlignment(Align.Center);
                stage.AddElement(_backgroundImage);
            }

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
            _backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, _forgeAtlas);
            _backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            _backButtonStyle.Font = _buttonFont;
            _backButton = new AtlasTextButton(BackButtonText, _backButtonStyle, ForgeShadow, ShadowOffset);
            _backButton.OnClicked += _ => _onBack();
            
            _backButtonCell = _mainTable.Add(_backButton).Center().Pad(20);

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
                ApplyDesignResolution();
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

            var metrics = ApplyBaseLayout(_mainTable, _leftColumnCell, _centerColumnCell, _rightColumnCell);

            var sideWidth = metrics.AvailableWidth * 0.25f;
            var centerWidth = metrics.AvailableWidth * 0.5f;

            _leftColumnCell.Width(sideWidth).GrowX();
            _centerColumnCell.Width(centerWidth).GrowX();
            _rightColumnCell.Width(sideWidth).GrowX();

            if (_backButtonCell != null && _backButtonStyle?.Font != null && _backButton != null)
            {
                if (metrics.AvailableWidth > 0)
                    _backButton.SetMaxWidth(metrics.AvailableWidth, wrapText: false, ellipsis: true);

                var buttonWidth = metrics.AvailableWidth > 0 ? Math.Min(_backButton.PreferredWidth, metrics.AvailableWidth) : _backButton.PreferredWidth;
                var buttonHeight = _backButton.PreferredHeight;
                _backButtonCell.Width(buttonWidth).Height(buttonHeight).Pad(metrics.ButtonPad);
            }

            _mainTable.InvalidateHierarchy();
        }
    }
}