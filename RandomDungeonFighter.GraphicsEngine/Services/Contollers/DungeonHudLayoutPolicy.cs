using Microsoft.Xna.Framework;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// HUD layout math and chrome constants extracted from <see cref="DungeonHudController"/>.
/// </summary>
public static class DungeonHudLayoutPolicy
{
    public const float CompletionOverlayDuration = 5f;
    public const float CompletionFadeStart = 2f;
    public const float ObjectivesPanelTopPaddingPx = 24f;
    public const float WalkTuningPanelBottomPaddingPx = 24f;
    public const float RightHudColumnEdgePaddingPx = 20f;
    public const float DungeonInfoPanelEdgePaddingPx = 20f;
    public const float BottomRightHudEdgePaddingPx = 20f;
    public const float ArenaBackButtonMinWidthPx = 180f;
    public const float ArenaBackButtonMinHeightPx = 40f;
    public const float LeaveDungeonButtonMinWidthPx = 200f;
    public const float LeaveDungeonButtonMinHeightPx = 40f;
    public const float DungeonEnterButtonMinWidthPx = 160f;
    public const float DungeonEnterButtonMinHeightPx = 36f;
    public const float DungeonBrowserScrollMinHeightPx = 80f;
    public const float StatusBarMinHeightPx = 30f;
    public const float WeaponOverallBarMinHeightPx = 15f;
    public const float DefaultFloatingMessageYRatio = 0.35f;

    public static int RightHudColumnAlign => (int)(Align.Top | Align.Right);
    public static int ObjectivesPanelAlign => (int)(Align.Top | Align.Center);
    public static int DungeonInfoTopAlign => (int)Align.Top;

    public static float ComputeStatusBarFillRatio(double current, double max) =>
        max > 0 ? (float)(current / max) : 0f;

    public static float ComputeCompletionOverlayAlpha(float timerSeconds, float duration, float fadeStart)
    {
        if (timerSeconds <= 0f)
            return 0f;
        if (timerSeconds >= duration)
            return 0f;
        if (timerSeconds <= fadeStart)
            return 1f;
        var fadeSpan = duration - fadeStart;
        return fadeSpan > 0f ? (duration - timerSeconds) / fadeSpan : 0f;
    }

    public static float ComputeFloatingTextScreenY(float screenHeight, float yRatio = DefaultFloatingMessageYRatio) =>
        screenHeight * yRatio;

    public static float ComputeFloatingTextScreenX(float screenWidth) =>
        screenWidth * 0.5f;

    public static Vector2 ComputeFloatingTextScreenPosition(
        float screenWidth,
        float screenHeight,
        float yRatio = DefaultFloatingMessageYRatio) =>
        new(ComputeFloatingTextScreenX(screenWidth), ComputeFloatingTextScreenY(screenHeight, yRatio));

    /// <summary>
    /// Alpha for completion overlay when <paramref name="remainingTimerSeconds"/> counts down to zero.
    /// </summary>
    public static float ComputeCompletionOverlayAlphaFromRemainingTimer(
        float remainingTimerSeconds,
        float duration,
        float fadeStart)
    {
        if (remainingTimerSeconds <= 0f)
            return 0f;
        if (remainingTimerSeconds > fadeStart)
            return 1f;
        return fadeStart > 0f ? remainingTimerSeconds / fadeStart : 0f;
    }

    public static Vector2 ComputeScaledTextScreenPosition(
        int viewportWidth,
        int viewportHeight,
        float measuredTextWidth,
        float measuredTextHeight,
        float scale) =>
        new(
            (viewportWidth - measuredTextWidth * scale) * 0.5f,
            (viewportHeight - measuredTextHeight * scale) * 0.5f);

    public static bool CompletionFadeStartsBeforeOverlayEnds(float fadeStart, float duration) =>
        fadeStart < duration;
}
