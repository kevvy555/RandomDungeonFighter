using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Systems;
using Nez.UI;
using Microsoft.Xna.Framework;
using System;
using System.Globalization;
using System.Net;

namespace RandomDungeonFighter.GraphicsEngine.UI.Helpers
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
        /// <returns>A configured GameSkin instance with custom font and shadow settings.</returns>
        public static GameSkin CreateGameSkin(NezContentManager contentManager)
        {
            BitmapFont font;
            
            try
            {
                // Load bitmap font (NezContentManager handles caching internally)
                font = contentManager.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
                
                // Verify the font loaded properly
                if (font == null)
                {
                    Debug.Error("Failed to load bitmap font, using default GameSkin");
                    return CreateDefaultGameSkin();
                }
                
                if (font.Textures == null || font.Textures.Length == 0)
                {
                    Debug.Error("Bitmap font loaded but textures are null. Check that FancyFont_0.png exists in Content/Fonts/");
                    return CreateDefaultGameSkin();
                }
            }
            catch (Exception ex)
            {
                Debug.Error($"Error loading bitmap font: {ex.Message}");
                return CreateDefaultGameSkin();
            }

            // Create GameSkin with default styles initialized
            var gameSkin = CreateDefaultGameSkin();

            // Update all text-based styles to use our custom font
            UpdateTextFieldStyle(gameSkin, font);
            UpdateLabelStyle(gameSkin, font);
            UpdateTextButtonStyle(gameSkin, font);
            UpdateCheckBoxStyle(gameSkin, font);
            UpdateSelectBoxStyle(gameSkin, font);
            UpdateListBoxStyle(gameSkin, font);

            // Load and configure atlas-based styles
            try
            {
                var forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
                if (forgeAtlas != null)
                {
                    ConfigureDefaultAtlasButtonStyle(gameSkin, forgeAtlas);
                    ConfigureAtlasSelectBoxStyle(gameSkin, forgeAtlas);
                }
            }
            catch (Exception ex)
            {
                Debug.Warn($"Failed to configure atlas styles: {ex.Message}");
            }

            return gameSkin;
        }

        /// <summary>
        /// Creates a GameSkin with default Nez Skin styles properly initialized.
        /// </summary>
        private static GameSkin CreateDefaultGameSkin()
        {
            var gameSkin = new GameSkin();
            
            // Initialize GameSkin with default Nez Skin styles
            var defaultSkin = Skin.CreateDefaultSkin();
            
            // Copy default styles to GameSkin
            CopyStylesFromDefault(gameSkin, defaultSkin);
            
            return gameSkin;
        }

        /// <summary>
        /// Copies all UI element styles from a source skin to the target skin.
        /// </summary>
        private static void CopyStylesFromDefault(Skin targetSkin, Skin sourceSkin)
        {
            // Get default styles and add them to the target skin with the "default" key
            try
            {
                var labelStyle = sourceSkin.Get<LabelStyle>();
                if (labelStyle != null) 
                    targetSkin.Add("default", labelStyle);

                var textButtonStyle = sourceSkin.Get<TextButtonStyle>();
                if (textButtonStyle != null) 
                    targetSkin.Add("default", textButtonStyle);

                var textFieldStyle = sourceSkin.Get<TextFieldStyle>();
                if (textFieldStyle != null) 
                    targetSkin.Add("default", textFieldStyle);

                var checkBoxStyle = sourceSkin.Get<CheckBoxStyle>();
                if (checkBoxStyle != null) 
                    targetSkin.Add("default", checkBoxStyle);

                var selectBoxStyle = sourceSkin.Get<SelectBoxStyle>();
                if (selectBoxStyle != null) 
                    targetSkin.Add("default", selectBoxStyle);

                var listBoxStyle = sourceSkin.Get<ListBoxStyle>();
                if (listBoxStyle != null) 
                    targetSkin.Add("default", listBoxStyle);

                var scrollPaneStyle = sourceSkin.Get<ScrollPaneStyle>();
                if (scrollPaneStyle != null) 
                    targetSkin.Add("default", scrollPaneStyle);

                var progressBarStyle = sourceSkin.Get<ProgressBarStyle>();
                if (progressBarStyle != null) 
                    targetSkin.Add("default", progressBarStyle);

                var sliderStyle = sourceSkin.Get<SliderStyle>();
                if (sliderStyle != null) 
                    targetSkin.Add("default", sliderStyle);

                var windowStyle = sourceSkin.Get<WindowStyle>();
                if (windowStyle != null) 
                    targetSkin.Add("default", windowStyle);

                var buttonStyle = sourceSkin.Get<ButtonStyle>();
                if (buttonStyle != null) 
                    targetSkin.Add("default", buttonStyle);

                var imageButtonStyle = sourceSkin.Get<ImageButtonStyle>();
                if (imageButtonStyle != null) 
                    targetSkin.Add("default", imageButtonStyle);

                var imageTextButtonStyle = sourceSkin.Get<ImageTextButtonStyle>();
                if (imageTextButtonStyle != null) 
                    targetSkin.Add("default", imageTextButtonStyle);

                var splitPaneStyle = sourceSkin.Get<SplitPaneStyle>();
                if (splitPaneStyle != null) 
                    targetSkin.Add("default", splitPaneStyle);

                var textTooltipStyle = sourceSkin.Get<TextTooltipStyle>();
                if (textTooltipStyle != null) 
                    targetSkin.Add("default", textTooltipStyle);
            }
            catch (Exception ex)
            {
                Debug.Error($"Error copying default skin styles: {ex.Message}");
            }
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
            style.FontColor = new Color(232, 230, 209);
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
            style.FontColor = new Color(232, 230, 209); // Match label color
            
            // Configure ListStyle if it exists
            if (style.ListStyle != null)
            {
                style.ListStyle.Font = font;
                
                // Configure selection highlight
                if (style.ListStyle.Selection == null)
                {
                    style.ListStyle.Selection = new PrimitiveDrawable(new Color(200, 150, 50, 150)); // Gold highlight
                }
            }
            
            // Configure ScrollStyle if it exists
            if (style.ScrollStyle != null)
            {
                // ScrollPane styling inherited from skin defaults
            }
        }

        private static void UpdateListBoxStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<ListBoxStyle>();
            style.Font = font;
            
            // Configure selection highlight
            if (style.Selection == null)
            {
                style.Selection = new PrimitiveDrawable(new Color(200, 150, 50, 150)); // Gold highlight
            }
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

        /// <summary>
        /// Configures SelectBox styling with atlas-based nine-slice backgrounds and colors.
        /// </summary>
        public static void ConfigureAtlasSelectBoxStyle(Skin skin, SpriteAtlas atlas)
        {
            if (skin == null)
                return;

            var selectBoxStyle = skin.Get<SelectBoxStyle>();

            // Configure SelectBox background states with 9-slices
            var background = UIDrawableManager.GetNineSlice(atlas, "DropDownListNormal", 6,6,6,6);
            background.MinHeight = 30;  // Allow the control to shrink below source image height
            background.MinWidth = 100;

            var backgroundOver = UIDrawableManager.GetNineSlice(atlas, "DropDownListBackGroundHover", 6, 6, 6, 6);
            backgroundOver.MinHeight = 30;
            backgroundOver.MinWidth = 100;

            var backgroundOpen = UIDrawableManager.GetNineSlice(atlas, "DropDownListNormal", 6, 6, 6, 6);
            backgroundOpen.MinHeight = 30;
            backgroundOpen.MinWidth = 100;

            var backgroundDisabled = UIDrawableManager.GetNineSlice(atlas, "DropDownListBackGroundDisabled", 6, 6, 6, 6);
            backgroundDisabled.MinHeight = 30;
            backgroundDisabled.MinWidth = 100;

            selectBoxStyle.Background = background;
            selectBoxStyle.BackgroundOver = backgroundOver;
            selectBoxStyle.BackgroundOpen = backgroundOpen;
            selectBoxStyle.BackgroundDisabled = backgroundDisabled;
           

            // Configure font color
            selectBoxStyle.FontColor = new Color(232, 230, 209);

            // Configure ListStyle for dropdown list
            if (selectBoxStyle.ListStyle != null)
            {
                var listBg = UIDrawableManager.GetNineSlice(atlas, "DropDownListNormal", 6, 6, 6, 6);
                listBg.MinHeight = 30;
                listBg.MinWidth = 100;
                // Zero out layout padding to work around Nez ListBox.GetItemIndexUnderMousePosition
                // formula bug: it miscalculates item index when Background has non-zero TopHeight/BottomHeight.
                // The 9-patch still renders its visual borders correctly (uses sprite slice margins, not these).
                listBg.TopHeight = 0;
                listBg.BottomHeight = 0;

                var listSelection = UIDrawableManager.GetNineSlice(atlas, "DropDownListBackGroundHover", 6, 6, 6, 6);
                listSelection.MinHeight = 30;
                listSelection.MinWidth = 100;

                var listHoverSelection = UIDrawableManager.GetNineSlice(atlas, "DropDownListBackGroundHover", 6, 6, 6, 6);
                listHoverSelection.MinHeight = 30;
                listHoverSelection.MinWidth = 100;

                selectBoxStyle.ListStyle.Background = listBg;
                selectBoxStyle.ListStyle.Selection = listSelection;
                selectBoxStyle.ListStyle.HoverSelection = listHoverSelection;
            }
        }
    }

    internal static class PhysicalQuantityFormatter
    {
        public static string FormatMassKg(double massKg)
            => $"{FormatSignificant(massKg, 3)} kg";

        public static string FormatVolumeM3(double volumeM3)
            => $"{FormatSignificant(volumeM3, 3)} m3";

        public static string FormatVolumeLitres(double litres)
            => $"{FormatSignificant(litres, 3)} L";

        private static string FormatSignificant(double value, int significantDigits)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return "0";

            var abs = Math.Abs(value);
            if (abs <= 0)
                return "0";

            var magnitude = (int)Math.Floor(Math.Log10(abs));
            var decimals = Math.Max(0, significantDigits - magnitude - 1);
            var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
            var text = rounded.ToString($"F{decimals}", CultureInfo.InvariantCulture);
            return text.TrimEnd('0').TrimEnd('.');
        }
    }
}
