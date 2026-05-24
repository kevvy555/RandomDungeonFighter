namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Menu scene layout constants and guards shared by <see cref="BaseScene"/> and <see cref="MainMenuScene"/>.
/// </summary>
public static class SceneBootstrapPolicy
{
    public const float MainMenuButtonRowHeightPixels = 50f;
    public const float MainMenuTableTopPaddingPixels = 150f;
    public const float MainMenuPanelInnerPaddingPixels = 40f;
    public const float MainMenuButtonMinWidthPixels = 600f;
    public const float MainMenuButtonTextPaddingHorizontalPixels = 24f;
    public const float MainMenuButtonRowGapPixels = 2f;
    public const float MainMenuButtonCellPadPixels = 0f;

    public static readonly string[] DefaultMenuFontPaths =
    {
        "Content/Fonts/CormorantRegular_22.fnt",
        "Content/Fonts/CormorantRegular_28.fnt",
        "Content/Fonts/CormorantBold_36.fnt",
        "Content/Fonts/CormorantBold_48.fnt",
        "Content/Fonts/CormorantBold_72.fnt",
        "Content/Fonts/FancyFont.fnt"
    };

    public static bool IsValidMenuFontIndex(int index, int fontCount) =>
        index >= 0 && index < fontCount;

    public static bool ShouldShowContinueButton(bool hasSaveGame) => hasSaveGame;

    public static bool ShouldShowArenaButton(bool arenaHandlerRegistered) =>
        arenaHandlerRegistered;
}
