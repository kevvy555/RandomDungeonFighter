using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Layout math for <see cref="MissingTextureRenderer"/> label scaling.
/// </summary>
internal static class MissingTextureRendererPolicy
{
    public static bool ShouldSkipDraw(string textureName, Vector2 textSize, Vector2 paddedArea) =>
        string.IsNullOrEmpty(textureName)
        || textSize.X <= 0
        || textSize.Y <= 0
        || paddedArea.X <= 0
        || paddedArea.Y <= 0;

    public static float ComputeTextScale(Vector2 textSize, Vector2 paddedArea)
    {
        var scale = Math.Min(paddedArea.X / textSize.X, paddedArea.Y / textSize.Y);
        return Math.Min(scale, 1f);
    }

    public static Vector2 ComputeCenteredTextPosition(Rectangle rect, Vector2 scaledTextSize) =>
        new(
            rect.X + (rect.Width - scaledTextSize.X) * 0.5f,
            rect.Y + (rect.Height - scaledTextSize.Y) * 0.5f);
}
