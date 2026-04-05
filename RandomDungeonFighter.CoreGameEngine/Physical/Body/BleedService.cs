using System;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Result of a single bleed tick on a creature.
/// </summary>
public sealed class BleedTickResult
{
    /// <summary>Total blood lost this tick (litres).</summary>
    public double BloodLost { get; init; }

    /// <summary>Blood ratio after this tick (0.0–1.0).</summary>
    public double BloodRatio { get; init; }

    /// <summary>Total active bleed rate across all wounded body parts (litres/sec).</summary>
    public double TotalBleedRate { get; init; }

    /// <summary>True if this tick caused lethal blood loss.</summary>
    public bool DeathOccurred { get; init; }
}

/// <summary>
/// Processes per-frame blood loss from all wounded body parts on a creature.
/// Sum all active bleed rates → reduce <see cref="BloodState.CurrentVolume"/>.
/// Death is detected when <see cref="BloodState.IsLethalLoss"/> becomes true.
/// </summary>
public sealed class BleedService
{
    /// <summary>
    /// Processes one tick of bleeding for the given creature.
    /// Sums active bleed rates from all body parts and drains blood volume.
    /// </summary>
    /// <param name="creature">The creature whose body parts may be bleeding.</param>
    /// <param name="deltaSeconds">Elapsed time since the last tick.</param>
    /// <returns>A result describing blood lost, current ratio, and whether death occurred.</returns>
    public BleedTickResult Update(CreatureEntity creature, double deltaSeconds)
    {
        if (deltaSeconds <= 0.0)
        {
            return new BleedTickResult
            {
                BloodLost = 0.0,
                BloodRatio = creature.Blood.BloodRatio,
                TotalBleedRate = 0.0,
                DeathOccurred = false
            };
        }

        var totalBleedRate = 0.0;
        foreach (var part in creature.BodyParts)
            totalBleedRate += part.ActiveBleedRate;

        var bloodLost = totalBleedRate * deltaSeconds;
        creature.Blood.CurrentVolume = Math.Max(0.0, creature.Blood.CurrentVolume - bloodLost);

        var deathOccurred = false;
        if (creature.Blood.IsLethalLoss && !creature.IsDead)
        {
            creature.IsDead = true;
            creature.IsActive = false;
            creature.Health = 0f;
            deathOccurred = true;
        }

        return new BleedTickResult
        {
            BloodLost = bloodLost,
            BloodRatio = creature.Blood.BloodRatio,
            TotalBleedRate = totalBleedRate,
            DeathOccurred = deathOccurred
        };
    }
}
