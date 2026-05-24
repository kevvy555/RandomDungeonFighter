using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Engine-agnostic menu layout sizing used by <see cref="BaseScene"/>.
/// Extracted so layout rules can be unit-tested without booting MonoGame/Nez.
/// </summary>
public static class SceneLayoutPolicy
{
    public static float ComputePadding(float screenWidth) =>
        Math.Clamp(screenWidth * 0.04f, 20f, 80f);

    public static float ComputeColumnPad(float screenWidth) =>
        Math.Clamp(screenWidth * 0.01f, 6f, 12f);

    public static float ComputeButtonPad(float screenHeight) =>
        Math.Clamp(screenHeight * 0.02f, 10f, 20f);

    public static float ComputeAvailableWidth(float screenWidth, float padding, float columnPad, int columnCount)
    {
        var availableWidth = screenWidth - (padding * 2) - (columnPad * 2 * columnCount);
        return availableWidth < 0 ? 0 : availableWidth;
    }
}
