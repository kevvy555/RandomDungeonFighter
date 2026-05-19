using System;

namespace RandomDungeonFighter.CoreGameEngine.Services.Mining;

/// <summary>
/// Per-swing volume jitter for mining visuals and resource chunks.
/// HP and pending-volume bookkeeping stay exact; jitter applies only to emitted presentation volume.
/// </summary>
public static class MiningVolumeVariation
{
    public const double MinMultiplier = 0.5;
    public const double MaxMultiplier = 1.5;

    /// <summary>
    /// Returns <paramref name="baseVolume"/> scaled by a uniform factor in [0.5, 1.5].
    /// Returns 0 when <paramref name="baseVolume"/> is &lt;= 0.
    /// </summary>
    public static double ApplyJitter(double baseVolume, Random rng)
    {
        ArgumentNullException.ThrowIfNull(rng);
        if (baseVolume <= 0.0)
            return 0.0;

        var multiplier = MinMultiplier + rng.NextDouble() * (MaxMultiplier - MinMultiplier);
        return Math.Max(0.0, baseVolume * multiplier);
    }
}
