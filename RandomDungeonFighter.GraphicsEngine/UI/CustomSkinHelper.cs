using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Systems;
using Nez.UI;
using Microsoft.Xna.Framework;
using System;
using System.Net;

namespace RandomDungeonFighter.GraphicsEngine.UI
{
    /// <summary>
    /// Helper class to create custom UI skins with bitmap fonts for the game.
    /// </summary>
    public static class CustomSkinHelper
    {
        private static readonly Color DefaultButtonTextColor = new(230, 215, 181);
        private const int DefaultSliceLeft = 20;
        private const int DefaultSliceRight = 20;
        private const int DefaultSliceTop = 15;
        private const int DefaultSliceBottom = 15;
        private const string DefaultUpSprite = "NotClickedButton2";
        private const string DefaultOverSprite = "ButtonHover2";
        private const string DefaultDownSprite = "ClickedButton2";

        public static NinePatchDrawable CreateNinePatch(SpriteAtlas atlas, string spriteName, int left, int right, int top, int bottom)
        {
            return UIDrawableManager.GetNineSlice(atlas, spriteName, left, right, top, bottom);
        }

        /// <summary>
        /// Creates a custom skin with the game's bitmap font applied to all UI elements.
        /// </summary>
        /// <param name="contentManager">The content manager to load the font from.</param>
        /// <returns>A configured Skin instance.</returns>
        public static Skin CreateGameSkin(NezContentManager contentManager)
        {
            BitmapFont font;
            
            try
            {
                // Load bitmap font (NezContentManager handles caching internally)
                font = contentManager.LoadBitmapFont("Content/Fonts/FancyFont.fnt");
                
                // Verify the font loaded properly
                if (font == null)
                {
                    Debug.Error("Failed to load bitmap font, using default skin");
                    return Skin.CreateDefaultSkin();
                }
                
                if (font.Textures == null || font.Textures.Length == 0)
                {
                    Debug.Error("Bitmap font loaded but textures are null. Check that FancyFont_0.png exists in Content/Fonts/");
                    return Skin.CreateDefaultSkin();
                }
            }
            catch (Exception ex)
            {
                Debug.Error($"Error loading bitmap font: {ex.Message}");
                return Skin.CreateDefaultSkin();
            }

            // Create default skin as base
            var skin = Skin.CreateDefaultSkin();

            // Update all text-based styles to use our custom font
            UpdateTextFieldStyle(skin, font);
            UpdateLabelStyle(skin, font);
            UpdateTextButtonStyle(skin, font);
            UpdateCheckBoxStyle(skin, font);
            UpdateSelectBoxStyle(skin, font);
            UpdateListBoxStyle(skin, font);

            return skin;
        }

        private static void UpdateTextFieldStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<TextFieldStyle>();
            style.Font = font;
            style.MessageFont = font;
        }

        private static void UpdateLabelStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<LabelStyle>();
            style.Font = font;
        }

        private static void UpdateTextButtonStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<TextButtonStyle>();
            style.Font = font;
            style.FontScaleX = 1.0f;
            style.FontScaleY = 1.0f;
        }

        public static void UpdateTextButtonStyle(TextButtonStyle style, BitmapFont font, SpriteAtlas atlas,
            string upSprite,
            string overSprite,
            string downSprite,
            string disabledSprite,
            string checkedSprite,
            string checkedOverSprite,
            int left,
            int right,
            int top,
            int bottom)
        {
            if (style == null)
                return;

            style.Font = font;
            style.FontColor = style.FontColor == default ? Color.White : style.FontColor;
            style.OverFontColor = style.OverFontColor == default ? style.FontColor : style.OverFontColor;
            style.DownFontColor = style.DownFontColor == default ? style.FontColor : style.DownFontColor;
            style.FontScaleX = 1.0f;
            style.FontScaleY = 1.0f;

            style.Up = CreateNinePatch(atlas, upSprite, left, right, top, bottom);
            style.Over = CreateNinePatch(atlas, overSprite, left, right, top, bottom);
            style.Down = CreateNinePatch(atlas, downSprite, left, right, top, bottom);
            style.Disabled = CreateNinePatch(atlas, disabledSprite ?? upSprite, left, right, top, bottom);
            style.Checked = CreateNinePatch(atlas, checkedSprite ?? downSprite, left, right, top, bottom);
            style.CheckedOver = CreateNinePatch(atlas, checkedOverSprite ?? overSprite, left, right, top, bottom);
        }

        private static void UpdateCheckBoxStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<CheckBoxStyle>();
            style.Font = font;
        }

        private static void UpdateSelectBoxStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<SelectBoxStyle>();
            style.Font = font;
        }

        private static void UpdateListBoxStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<ListBoxStyle>();
            style.Font = font;
        }

        public static void ConfigureDefaultAtlasButtonStyle(Skin skin, SpriteAtlas atlas)
        {
            if (skin == null)
                return;

            var style = skin.Get<TextButtonStyle>();
            style.FontColor = DefaultButtonTextColor;
            style.OverFontColor = DefaultButtonTextColor;
            style.DownFontColor = DefaultButtonTextColor;

            UpdateTextButtonStyle(style, style.Font, atlas,
                upSprite: DefaultUpSprite,
                overSprite: DefaultOverSprite,
                downSprite: DefaultDownSprite,
                disabledSprite: DefaultUpSprite,
                checkedSprite: DefaultDownSprite,
                checkedOverSprite: DefaultOverSprite,
                left: DefaultSliceLeft,
                right: DefaultSliceRight,
                top: DefaultSliceTop,
                bottom: DefaultSliceBottom);
        }
    }
}
