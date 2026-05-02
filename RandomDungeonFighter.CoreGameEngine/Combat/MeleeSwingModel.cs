using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Melee swing contact profile used for resolve-time hit testing.
/// </summary>
public enum MeleeSwingType
{
    Forward = 0,
    Side = 1,
    /// <summary>Extend, full rotation with weapon out, recover; single-impact resolve at mid-spin.</summary>
    Whirl = 2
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
public readonly record struct MonsterSwingWeights(double ForwardWeight, double SideWeight, double WhirlWeight)
{
    public static MonsterSwingWeights Default => new(0.55, 0.28, 0.17);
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
            // Broad contact band at ~70% effective reach during spin; arc generous for rotating sweep.
            MeleeSwingType.Whirl => new MeleeSwingSpec(
                ReachMultiplier: 0.70,
                HalfAngleDegrees: 160f,
                ThicknessTiles: 0.60f,
                MinDistanceTiles: 0.0f),
            _ => throw new ArgumentOutOfRangeException(nameof(swingType), swingType, "Unknown melee swing type.")
        };
    }

    public static MeleeSwingType SelectMonsterSwingType(
        Random rng,
        MonsterSwingWeights weights)
    {
        var f = Math.Max(0.0, weights.ForwardWeight);
        var s = Math.Max(0.0, weights.SideWeight);
        var w = Math.Max(0.0, weights.WhirlWeight);
        var sum = f + s + w;
        if (sum <= 0.0)
            return MeleeSwingType.Forward;
        var r = rng.NextDouble() * sum;
        if (r < f)
            return MeleeSwingType.Forward;
        r -= f;
        if (r < s)
            return MeleeSwingType.Side;
        return MeleeSwingType.Whirl;
    }
}
