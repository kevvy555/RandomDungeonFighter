using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Projectile travel interpolation for <see cref="SeveredLimbManager"/>.
/// </summary>
public static class SeveredLimbTravelPolicy
{
    public const float MaxDeltaTimeStep = 0.05f;

    public static float ClampDeltaTimeStep(float deltaTime) =>
        Math.Min(deltaTime, MaxDeltaTimeStep);

    public static float ComputeTravelT(float elapsedSec, float durationSec) =>
        durationSec > 0f
            ? Math.Clamp(elapsedSec / durationSec, 0f, 1f)
            : 1f;

    public static (float WorldX, float WorldY) InterpolateWorldPosition(
        float originX, float originY,
        float landingX, float landingY,
        float t) =>
        (originX + (landingX - originX) * t, originY + (landingY - originY) * t);

    public static bool HasReachedLanding(float t) => t >= 1f;

    public static float ComputeRotationSpeed(double rngUnit, double rngSign) =>
        (2f + (float)rngUnit * 6f) * (rngSign < 0.5 ? -1f : 1f);
}
