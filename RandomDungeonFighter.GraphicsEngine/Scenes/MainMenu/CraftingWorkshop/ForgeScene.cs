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

        // Virtual safe area (UI authored in this coordinate space)
        private const float VIRTUAL_W = 1920f;
        private const float VIRTUAL_H = 1080f;

        // References we need to update on resize
        private UICanvas _canvas;
        private Image _bgImage;
        private Table _safeRoot;

        // Track window size so we can detect resize
        private int _lastScreenW = -1;
        private int _lastScreenH = -1;

        public ForgeScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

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

            SetupUI();

            // Apply initial layout after everything is created
            ApplyResponsiveLayout(force: true);
        }

        public override void Update()
        {
            base.Update();

            // If window size changes, recompute safeRoot transform (and ensure bg stays correct)
            ApplyResponsiveLayout(force: false);
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = true;
            _canvas.RenderLayer = 0;

            var stage = _canvas.Stage;

            // 1) Background layer: put it in a full-screen table so it always fits Stage bounds.
            //    This is more reliable than relying on FillParent alone when resizing.
            var bgRoot = stage.AddElement(new Table());
            bgRoot.SetFillParent(true);

            if (_backgroundTexture != null)
            {
                _bgImage = new Image(new Sprite(_backgroundTexture));
                _bgImage.SetScaling(Scaling.Fit);         // keeps aspect; letterboxes if needed
                _bgImage.SetAlignment(Align.Center);

                bgRoot.Add(_bgImage).Grow();
            }

            var skin = CustomSkinHelper.CreateGameSkin(Content);

            // 2) Safe-root (virtual 1920x1080 space). We create it once,
            //    then we scale/position it in ApplyResponsiveLayout on resize.
            _safeRoot = stage.AddElement(new Table());
            _safeRoot.SetSize(VIRTUAL_W, VIRTUAL_H);

            // 3) Load 9-slice texture for column borders
            NinePatchDrawable columnBorder = null;
            try
            {
                var borderTexture = Content.LoadTexture("Images/UI/Forge9Slice");
                columnBorder = new NinePatchDrawable(borderTexture, 108, 108, 92, 92);
                Debug.Log("Successfully loaded Forge9Slice texture");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load Forge9Slice: {ex.Message}");
            }

            // 4) Main content inside safeRoot (3 columns)
            var contentTable = new Table();
            contentTable.SetFillParent(true);

            // NOTE: Pad(top, left, bottom, right)
            contentTable.Pad(80, 80, 110, 80);

            _safeRoot.Add(contentTable).Grow();

            var leftRightColumnWidth = 360f;
            var centerColumnWidth = 720f;

            var column1 = CreateColumn(skin, columnBorder);
            contentTable.Add(column1).Width(leftRightColumnWidth).GrowY().Pad(10);

            var column2 = CreateColumn(skin, columnBorder);
            contentTable.Add(column2).Width(centerColumnWidth).GrowY().Pad(10);

            var column3 = CreateColumn(skin, columnBorder);
            contentTable.Add(column3).Width(leftRightColumnWidth).GrowY().Pad(10);

            // 5) Back button inside safeRoot so it stays in the safe area
            var backBar = new Table();
            backBar.SetFillParent(true);
            backBar.Bottom().PadBottom(30);
            _safeRoot.AddElement(backBar);

            var backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 2.0f;
            backButtonStyle.FontScaleY = 2.0f;

            var backButtonCell = backBar.Add(new TextButton("Back to Workshop", backButtonStyle));
            backButtonCell.SetMinWidth(320).SetMinHeight(70);

            var backButton = backButtonCell.GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += _ => _onBack();

            Debug.Log($"ForgeScene UI setup complete. Canvas RenderLayer: {_canvas.RenderLayer}");
        }

        /// <summary>
        /// Keeps background + safeRoot aligned when the game window changes size.
        /// </summary>
        private void ApplyResponsiveLayout(bool force)
        {
            int sw = Screen.Width;
            int sh = Screen.Height;

            if (!force && sw == _lastScreenW && sh == _lastScreenH)
                return;

            _lastScreenW = sw;
            _lastScreenH = sh;

            // --- 1) Determine the rectangle where the background IMAGE actually draws (Scaling.Fit) ---
            // If background isn't available, fall back to full screen.
            float bgRectX = 0f, bgRectY = 0f, bgRectW = sw, bgRectH = sh;

            if (_backgroundTexture != null)
            {
                float texW = _backgroundTexture.Width;
                float texH = _backgroundTexture.Height;

                // Fit: preserve aspect, show whole image, letterbox as needed
                float bgScale = MathF.Min(sw / texW, sh / texH);

                bgRectW = texW * bgScale;
                bgRectH = texH * bgScale;
                bgRectX = (sw - bgRectW) * 0.5f;
                bgRectY = (sh - bgRectH) * 0.5f;
            }

            // --- 2) Fit the SAFE UI (virtual 1920x1080) inside the background rect ---
            float scale = MathF.Min(bgRectW / VIRTUAL_W, bgRectH / VIRTUAL_H);

            float uiW = VIRTUAL_W * scale;
            float uiH = VIRTUAL_H * scale;

            // --- 3) Center safeRoot within the background rect ---
            float offsetX = bgRectX + (bgRectW - uiW) * 0.5f;
            float offsetY = bgRectY + (bgRectH - uiH) * 0.5f;

            if (_safeRoot != null)
            {
                _safeRoot.SetPosition(offsetX, offsetY);
                _safeRoot.SetScale(scale);
            }

            // Background stays correct automatically via bgRoot.Grow()
            if (_bgImage != null)
                _bgImage.InvalidateHierarchy();

            Debug.Log($"UI layout updated: screen={sw}x{sh}, bgRect=({bgRectX:0.#},{bgRectY:0.#},{bgRectW:0.#},{bgRectH:0.#}), scale={scale:0.###}");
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