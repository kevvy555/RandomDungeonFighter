using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

/// <summary>
/// Pause/save UI feedback extracted from <see cref="SaveGameScene"/>.
/// </summary>
public static class SaveGameScenePolicy
{
    public const float ButtonPadPixels = 7.5f;
    public const float ButtonMinWidthPixels = 300f;
    public const float RowPadTopPixels = 15f;
    public const float NotificationRowPadTopPixels = 30f;
    public const float TitlePadBottomPixels = 40f;
    public const float NotificationFontScale = 3f;

    public static readonly Color TitleColor = new(255, 215, 0);
    public static readonly Color SuccessColor = new(50, 205, 50);
    public static readonly Color FailureColor = new(255, 80, 80);

    public static string FormatSaveNotificationText(bool success) =>
        success ? "Game Saved!" : "Save Failed!";

    public static Color ResolveSaveNotificationColor(bool success) =>
        success ? SuccessColor : FailureColor;
}
