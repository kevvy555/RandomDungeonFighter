using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.SinglePlayer;

/// <summary>
/// Pure UI and preview helpers extracted from <see cref="DungeonGenerationScene"/>.
/// </summary>
public static class DungeonGenerationScenePolicy
{
    public const float PreviewZoomMin = 0.25f;
    public const float PreviewZoomMax = 16f;
    public const float PreviewZoomWheelFactor = 1.15f;

    public static (int Min, int Max) NormalizeSliderBounds(int min, int max) =>
        min >= max ? (min, min + 1) : (min, max);

    public static string FormatSliderValue(int value) => value.ToString();

    public static long ClampPreviewZ(long z, long minZ, long maxZ) => Math.Clamp(z, minZ, maxZ);

    public static float ApplyPreviewZoom(float currentZoom, int wheelDelta)
    {
        if (wheelDelta == 0)
            return currentZoom;

        var factor = wheelDelta > 0 ? PreviewZoomWheelFactor : 1f / PreviewZoomWheelFactor;
        return Math.Clamp(currentZoom * factor, PreviewZoomMin, PreviewZoomMax);
    }

    public static string FormatJunctionTotalLabel(int totalPercent) => $"Total: {totalPercent}%";

    public static bool IsJunctionTotalValid(int totalPercent) => totalPercent == 100;

    public static Color ResolveJunctionTotalColor(int totalPercent) =>
        IsJunctionTotalValid(totalPercent) ? Color.LightGreen : Color.Red;

    public static bool IsPresetNameValid(string? name) =>
        !string.IsNullOrWhiteSpace(name);
}
