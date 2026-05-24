using System;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Burst sizing for <see cref="BloodHitBurstFactory"/> from wound severity and damage ratio.
/// </summary>
internal static class BloodHitBurstPolicy
{
    public static (int ParticleCount, float SizeMul, float SpeedMul, float LifespanSec) ResolveBurstParameters(
        WoundSeverity woundType,
        double damageRatio)
    {
        var (particleCount, sizeMul, speedMul, lifespan) = woundType switch
        {
            WoundSeverity.DeepWound => (40, 1.6f, 1.4f, 0.55f),
            WoundSeverity.Cut => (20, 1.2f, 1.0f, 0.45f),
            _ => (8, 0.8f, 0.7f, 0.35f)
        };

        var ratioBoost = (float)Math.Clamp(damageRatio * 2.0, 0.5, 2.0);
        particleCount = (int)(particleCount * ratioBoost);
        return (particleCount, sizeMul, speedMul, lifespan);
    }
}
