using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// Pure draw-order and HUD placement helpers extracted from <see cref="DungeonRenderCoordinator"/>.
/// </summary>
public static class DungeonRenderCoordinatorPolicy
{
    public const float SwingHudTopMarginPixels = 20f;

    public static float ComputeCenteredHudTextX(int viewportWidth, float measuredTextWidth) =>
        (viewportWidth - measuredTextWidth) * 0.5f;

    public static Vector2 ClampLegacyCamera(Vector2 desiredCam, float mapWidthPx, float mapHeightPx, int viewportWidth, int viewportHeight)
    {
        var maxCam = new Vector2(
            MathF.Max(0, mapWidthPx - viewportWidth),
            MathF.Max(0, mapHeightPx - viewportHeight));
        return new Vector2(
            Math.Clamp(desiredCam.X, 0f, maxCam.X),
            Math.Clamp(desiredCam.Y, 0f, maxCam.Y));
    }

    public static float ComputeCameraSmoothingFactor(float cameraSmoothing, float deltaTime) =>
        1f - MathF.Exp(-cameraSmoothing * deltaTime);

    public static Vector2 SmoothCamera(Vector2 current, Vector2 desired, float smoothingFactor) =>
        Vector2.Lerp(current, desired, smoothingFactor);

    public static Vector2 SnapCameraToPixel(Vector2 cameraPx) =>
        new(MathF.Round(cameraPx.X), MathF.Round(cameraPx.Y));

    public static float ComputeSwingHudY(float measuredTextHeight) =>
        SwingHudTopMarginPixels + measuredTextHeight;

    public static void DrawFloorChunksAndPlayerInOrder(Action drawFloorChunks, Action drawPlayerPass)
    {
        drawFloorChunks();
        drawPlayerPass();
    }
}
