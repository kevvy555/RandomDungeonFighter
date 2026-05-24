using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Flow-driven particle tuning for <see cref="BloodDripEmitterFactory"/>.
/// </summary>
internal static class BloodDripEmitterPolicy
{
    public const float MaxExpectedFlowRateLitresPerSec = 0.12f;
    public const float EmissionRateMin = 6f;
    public const float EmissionRateMax = 64f;
    public const float SpeedMin = 8f;
    public const float SpeedMax = 20f;

    public static float ComputeFlowT(double bleedRate, int cuts, int deepWounds)
    {
        var rateT = (float)Math.Clamp(bleedRate / MaxExpectedFlowRateLitresPerSec, 0.0, 1.0);
        var woundAmplifier = 1f + cuts * 0.04f + deepWounds * 0.12f;
        return Math.Clamp(rateT * woundAmplifier, 0f, 1f);
    }

    public static (float EmissionRate, float Speed, float SpreadX, float SpreadY, float FinishSize) ResolveTuning(
        double bleedRate,
        int cuts,
        int deepWounds,
        float spawnSpreadXMin,
        float spawnSpreadXMax,
        float spawnSpreadYMin,
        float spawnSpreadYMax,
        float finishSizeMin,
        float finishSizeMax)
    {
        var flowT = ComputeFlowT(bleedRate, cuts, deepWounds);
        return (
            MathHelper.Lerp(EmissionRateMin, EmissionRateMax, flowT),
            MathHelper.Lerp(SpeedMin, SpeedMax, flowT),
            MathHelper.Lerp(spawnSpreadXMin, spawnSpreadXMax, flowT),
            MathHelper.Lerp(spawnSpreadYMin, spawnSpreadYMax, flowT),
            MathHelper.Lerp(finishSizeMin, finishSizeMax, flowT));
    }
}
