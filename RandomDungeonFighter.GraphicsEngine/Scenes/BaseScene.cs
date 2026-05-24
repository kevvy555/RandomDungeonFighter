using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using System;
using System.Collections.Generic;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Scenes
{
    public abstract class BaseScene : Scene
    {
        private static readonly Dictionary<string, BitmapFont> FontCache = new(StringComparer.OrdinalIgnoreCase);
        protected readonly List<BitmapFont> Fonts = new();

        private static readonly string[] DefaultFontPaths = SceneBootstrapPolicy.DefaultMenuFontPaths;

        protected void InitializeMenuScene(Color? clearColor = null)
        {
            ApplyDesignResolution();
            ClearColor = clearColor ?? Color.Black;

            if (Fonts.Count == 0)
            {
                FontCache.Clear();
                Fonts.AddRange(LoadFonts(DefaultFontPaths));
            }
        }

        protected void ApplyDesignResolution()
        {
            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);
        }

        protected BitmapFont GetDefaultFont(int index)
        {
            BitmapFont font = null;
            if (SceneBootstrapPolicy.IsValidMenuFontIndex(index, Fonts.Count))
                font = Fonts[index];

            if (font?.Textures == null || font.Textures.Length == 0 || font.Textures[0].IsDisposed)
                return Graphics.Instance.BitmapFont;

            return font;
        }

        protected BitmapFont LoadFont(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
                return null;

            if (FontCache.TryGetValue(assetPath, out var cachedFont))
            {
                if (cachedFont?.Textures != null && cachedFont.Textures.Length > 0
                    && !cachedFont.Textures[0].IsDisposed)
                    return cachedFont;

                FontCache.Remove(assetPath);
            }


                var font = Content.LoadBitmapFont(assetPath);
                if (font == null)
                {
                    Debug.Error($"Failed to load bitmap font '{assetPath}': Font is null");
                    return null;
                }

                if (font.Textures == null || font.Textures.Length == 0)
                {
                    Debug.Error($"Bitmap font '{assetPath}' has no textures. Ensure the .png files are processed in Content.mgcb with TextureImporter/TextureProcessor.");
                    return null;
                }

                FontCache[assetPath] = font;
                Debug.Log($"Successfully loaded font '{assetPath}' with {font.Textures.Length} texture(s)");
                return font;

        }

        protected List<BitmapFont> LoadFonts(params string[] assetPaths)
        {
            var fonts = new List<BitmapFont>();
            if (assetPaths == null)
                return fonts;

            foreach (var assetPath in assetPaths)
            {
                var font = LoadFont(assetPath);
                if (font != null)
                    fonts.Add(font);
            }

            return fonts;
        }

        protected readonly record struct LayoutMetrics(
            float ScreenWidth,
            float ScreenHeight,
            float Padding,
            float ColumnPad,
            float ButtonPad,
            float AvailableWidth);

        protected LayoutMetrics ApplyBaseLayout(Table mainTable, params Cell[] columnCells)
        {
            var screenWidth = Screen.Width;
            var screenHeight = Screen.Height;
            var padding = SceneLayoutPolicy.ComputePadding(screenWidth);
            var columnPad = SceneLayoutPolicy.ComputeColumnPad(screenWidth);
            var buttonPad = SceneLayoutPolicy.ComputeButtonPad(screenHeight);

            if (mainTable != null)
                mainTable.Pad(padding, padding, padding, padding);

            if (columnCells != null)
            {
                foreach (var cell in columnCells)
                    cell?.Pad(columnPad);
            }

            var columnCount = columnCells?.Length ?? 0;
            var availableWidth = SceneLayoutPolicy.ComputeAvailableWidth(screenWidth, padding, columnPad, columnCount);

            return new LayoutMetrics(screenWidth, screenHeight, padding, columnPad, buttonPad, availableWidth);
        }

        protected readonly record struct MenuUiContext(UICanvas Canvas, Stage Stage, Skin Skin, TextButtonStyle ButtonStyle);

        protected MenuUiContext CreateMenuUi(SpriteAtlas atlas, int fontIndex = 2, int renderLayer = 0, string backgroundTexturePath = "Images/UI/Forge")
        {
            var uiEntity = CreateEntity("ui");
            var canvas = uiEntity.AddComponent(new UICanvas());
            // Use scaled mouse (Nez.Scene resolution mapping) so hit-testing matches the rendered backbuffer on Windows DPI setups.
            canvas.IsFullScreen = false;
            canvas.RenderLayer = renderLayer;

            var stage = canvas.Stage;

            if (!string.IsNullOrWhiteSpace(backgroundTexturePath))
            {
                var backgroundTexture = Content.LoadTexture(backgroundTexturePath);
                var backgroundImage = new Image(new Sprite(backgroundTexture));
                backgroundImage.FillParent = true;
                backgroundImage.SetScaling(Scaling.Fill);
                backgroundImage.SetAlignment(Align.Center);
                stage.AddElement(backgroundImage);
            }

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, atlas);

            var buttonStyle = skin.Get<TextButtonStyle>().Clone();
            buttonStyle.Font = GetDefaultFont(fontIndex);

            return new MenuUiContext(canvas, stage, skin, buttonStyle);
        }
    }
}
