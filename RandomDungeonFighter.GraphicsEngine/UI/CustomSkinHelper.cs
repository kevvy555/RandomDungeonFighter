using Nez;
using Nez.BitmapFonts;
using Nez.Systems;
using Nez.UI;
using System;

namespace RandomDungeonFighter.GraphicsEngine.UI
{
    /// <summary>
    /// Helper class to create custom UI skins with bitmap fonts for the game.
    /// </summary>
    public static class CustomSkinHelper
    {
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
    }
}
