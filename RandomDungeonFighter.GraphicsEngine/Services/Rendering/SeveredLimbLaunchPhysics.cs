using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Ground-slide severed-limb motion: parts fall outward within a small tile radius of the sever point.
/// Stronger hits move faster, not farther vertically.
/// </summary>
internal static class SeveredLimbLaunchPhysics
{
    internal const float MaxScatterRadiusTiles = 2f;
    internal const float MinTravelDurationSec = 0.18f;
    internal const float MaxTravelDurationSec = 0.55f;
    internal const float MaxIntensity = 1.75f;
    internal const float MinIntensity = 0.3f;

    internal readonly struct ScatterTarget
    {
        public float OffsetWorldX { get; init; }
        public float OffsetWorldY { get; init; }
        public float TravelDurationSec { get; init; }
    }

    internal static float ComputeIntensity(double damageDealt) =>
        Math.Clamp((float)(damageDealt / 20.0), MinIntensity, MaxIntensity);

    /// <summary>
    /// Picks a random landing offset in world tiles within <see cref="MaxScatterRadiusTiles"/> of origin.
    /// </summary>
    internal static ScatterTarget PickScatterTarget(
        double damageDealt,
        double randomAngle01,
        double randomRadius01)
    {
        var intensity = ComputeIntensity(damageDealt);
        var angle = (float)(randomAngle01 * Math.PI * 2.0);
        var radius = (float)(randomRadius01 * MaxScatterRadiusTiles);
        var offsetX = MathF.Cos(angle) * radius;
        var offsetY = MathF.Sin(angle) * radius;
        var duration = Math.Clamp(MaxTravelDurationSec - intensity * 0.12f, MinTravelDurationSec, MaxTravelDurationSec);
        return new ScatterTarget
        {
            OffsetWorldX = offsetX,
            OffsetWorldY = offsetY,
            TravelDurationSec = duration
        };
    }
}
