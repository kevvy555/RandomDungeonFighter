using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.UI;

/// <summary>
/// Shared visuals for main HUD panels (character stats, dungeon list, combat condition, etc.).
/// </summary>
public static class HudPanelChrome
{
    /// <summary>Inner content width used for status bars and dungeon list scroll area.</summary>
    public const float ContentMinWidth = 300f;

    public const float HorizontalPadding = 12f;

    /// <summary>Minimum outer width: content plus horizontal padding on both sides.</summary>
    public const float OuterMinWidth = ContentMinWidth + 2f * HorizontalPadding;

    public static readonly Color Background = new(0, 0, 0, 180);
}