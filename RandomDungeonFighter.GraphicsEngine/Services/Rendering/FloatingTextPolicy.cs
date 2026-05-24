namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Pure helpers for <see cref="FloatingTextManager"/> drift and fade.
/// </summary>
internal static class FloatingTextPolicy
{
    public const float DriftSpeedPixelsPerSecond = 40f;
    public const float RiseSpeedPixelsPerSecond = 20f;
    public const float FadeWindowSeconds = 0.3f;

    public static float ComputeFadeAlpha(float lifetimeSeconds) =>
        lifetimeSeconds < FadeWindowSeconds ? lifetimeSeconds / FadeWindowSeconds : 1f;

    public static float ComputeHorizontalDrift(float deltaTime, bool driftLeft) =>
        (driftLeft ? -DriftSpeedPixelsPerSecond : DriftSpeedPixelsPerSecond) * deltaTime;

    public static float ComputeVerticalRise(float deltaTime) =>
        -RiseSpeedPixelsPerSecond * deltaTime;
}
