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

        private static readonly string[] DefaultFontPaths =
        {
            "Content/Fonts/CormorantRegular_22.fnt",
            "Content/Fonts/CormorantRegular_28.fnt",
            "Content/Fonts/CormorantBold_36.fnt",
            "Content/Fonts/CormorantBold_48.fnt",
            "Content/Fonts/CormorantBold_72.fnt",
            "Content/Fonts/FancyFont.fnt"
        };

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
            if (index >= 0 && index < Fonts.Count)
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
            var padding = Math.Clamp(screenWidth * 0.04f, 20f, 80f);
            var columnPad = Math.Clamp(screenWidth * 0.01f, 6f, 12f);
            var buttonPad = Math.Clamp(screenHeight * 0.02f, 10f, 20f);

            if (mainTable != null)
                mainTable.Pad(padding, padding, padding, padding);

            if (columnCells != null)
            {
                foreach (var cell in columnCells)
                    cell?.Pad(columnPad);
            }

            var columnCount = columnCells?.Length ?? 0;
            var availableWidth = screenWidth - (padding * 2) - (columnPad * 2 * columnCount);
            if (availableWidth < 0)
                availableWidth = 0;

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
