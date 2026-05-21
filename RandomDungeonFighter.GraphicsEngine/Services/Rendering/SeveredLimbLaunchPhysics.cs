using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Launch velocity caps for severed-limb projectiles (testable, separate from simulation).
/// </summary>
internal static class SeveredLimbLaunchPhysics
{
    internal const float MaxIntensity = 1.75f;
    internal const float MinIntensity = 0.3f;
    internal const float MaxUpwardVelocity = 750f;
    internal const float MaxHorizontalSpeed = 420f;
    internal const float MaxScreenDriftTiles = 2.5f;

    internal readonly struct LaunchVelocities
    {
        public float VelocityX { get; init; }
        public float VelocityY { get; init; }
        public float VelocityZ { get; init; }
    }

    internal static float ComputeIntensity(double damageDealt) =>
        Math.Clamp((float)(damageDealt / 20.0), MinIntensity, MaxIntensity);

    internal static LaunchVelocities ComputeLaunchVelocities(
        double damageDealt,
        float launchDirX,
        float launchDirY,
        double upwardRandom01)
    {
        var intensity = ComputeIntensity(damageDealt);

        var velocityX = launchDirX * SeveredLimbManager.BaseLaunchSpeed * intensity;
        var velocityY = launchDirY * SeveredLimbManager.BaseLaunchSpeed * intensity * 0.5f;
        var velocityZ = SeveredLimbManager.BaseUpwardSpeed * intensity
            * (0.7f + (float)upwardRandom01 * 0.6f);

        velocityX = Math.Clamp(velocityX, -MaxHorizontalSpeed, MaxHorizontalSpeed);
        velocityY = Math.Clamp(velocityY, -MaxHorizontalSpeed, MaxHorizontalSpeed);
        velocityZ = Math.Min(velocityZ, MaxUpwardVelocity);

        return new LaunchVelocities
        {
            VelocityX = velocityX,
            VelocityY = velocityY,
            VelocityZ = velocityZ
        };
    }

    internal static (float ScreenX, float ScreenY) ClampScreenDrift(
        float initialScreenX,
        float initialScreenY,
        float screenX,
        float screenY,
        float tileSize)
    {
        if (tileSize <= 0f)
            return (screenX, screenY);

        var maxDriftPx = MaxScreenDriftTiles * tileSize;
        var driftX = screenX - initialScreenX;
        var driftY = screenY - initialScreenY;

        if (Math.Abs(driftX) > maxDriftPx)
            screenX = initialScreenX + Math.Sign(driftX) * maxDriftPx;
        if (Math.Abs(driftY) > maxDriftPx)
            screenY = initialScreenY + Math.Sign(driftY) * maxDriftPx;

        return (screenX, screenY);
    }
}
