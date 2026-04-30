using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Melee swing contact profile used for resolve-time hit testing.
/// </summary>
public enum MeleeSwingType
{
    Forward = 0,
    Side = 1
}

/// <summary>
/// Geometric tuning parameters for a melee swing shape.
/// </summary>
public readonly record struct MeleeSwingSpec(
    double ReachMultiplier,
    float HalfAngleDegrees,
    float ThicknessTiles,
    float MinDistanceTiles);

/// <summary>
/// Weighted random selection settings for monster swing types.
/// </summary>
public readonly record struct MonsterSwingWeights(double ForwardWeight, double SideWeight)
{
    public static MonsterSwingWeights Default => new(0.7, 0.3);
}

/// <summary>
/// Shared swing model helpers (shape specs + weighted random choice).
/// </summary>
public static class MeleeSwingModel
{
    public static MeleeSwingSpec GetSpec(MeleeSwingType swingType)
    {
        return swingType switch
        {
            // Tight frontal thrust/chop contact.
            MeleeSwingType.Forward => new MeleeSwingSpec(
                ReachMultiplier: 1.0,
                HalfAngleDegrees: 22f,
                ThicknessTiles: 0.35f,
                MinDistanceTiles: 0.0f),
            // Broader lateral slash; slightly shorter effective reach.
            MeleeSwingType.Side => new MeleeSwingSpec(
                ReachMultiplier: 0.85,
                HalfAngleDegrees: 75f,
                ThicknessTiles: 0.55f,
                MinDistanceTiles: 0.15f),
            _ => throw new ArgumentOutOfRangeException(nameof(swingType), swingType, "Unknown melee swing type.")
        };
    }

    public static MeleeSwingType SelectMonsterSwingType(
        Random rng,
        MonsterSwingWeights weights)
    {
        var f = Math.Max(0.0, weights.ForwardWeight);
        var s = Math.Max(0.0, weights.SideWeight);
        var sum = f + s;
        if (sum <= 0.0)
            return MeleeSwingType.Forward;
        return rng.NextDouble() < (f / sum) ? MeleeSwingType.Forward : MeleeSwingType.Side;
    }
}
