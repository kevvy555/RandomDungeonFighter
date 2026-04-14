using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Result of armour resolution for a single hit.
/// Pure calculation — no side effects applied.
/// </summary>
public sealed class ArmourResolutionResult
{
    /// <summary>Damage remaining after armour reduction.</summary>
    public double DamageAfterArmour { get; set; }

    /// <summary>Armour parts broken during this resolution.</summary>
    public List<ArmourBreakEntry> BreakEntries { get; } = new();
}

/// <summary>
/// Resolves worn armour at the hit location, calculates damage reduction and durability loss,
/// and reports breaks via <see cref="ArmourBreakEntry"/>.
/// Pure calculation — does NOT create scrap or update equipment state.
/// </summary>
public sealed class ArmourResolutionService
{
    /// <summary>
    /// Resolves armour protection for a hit on the specified body part.
    /// Iterates worn items outermost-first, each absorbing damage proportional to coverage and thickness.
    /// </summary>
    /// <param name="hitPart">The body part that was hit.</param>
    /// <param name="rawDamage">Incoming raw damage before armour reduction.</param>
    /// <param name="strikeIntensity">Force/intensity of the strike (affects durability loss).</param>
    /// <param name="weaponSurfaceHardness">Hardness of the striking weapon surface.</param>
    /// <param name="armourCoverages">All armour coverage entries for the creature.</param>
    /// <param name="rng">Random number generator for coverage hit chance.</param>
    /// <returns>Resolution result with remaining damage and any break entries.</returns>
    public ArmourResolutionResult Resolve(
        BodyPartComponent hitPart,
        double rawDamage,
        double strikeIntensity,
        double weaponSurfaceHardness,
        IReadOnlyList<ArmourPartCoverage>? armourCoverages,
        Random rng)
    {
        var result = new ArmourResolutionResult { DamageAfterArmour = rawDamage };

        if (armourCoverages == null || armourCoverages.Count == 0)
            return result;

        var remainingDamage = rawDamage;

        // Process armour layers covering the hit body part (outermost first)
        for (int i = armourCoverages.Count - 1; i >= 0; i--)
        {
            var coverage = armourCoverages[i];

            if (coverage.BodyPartId != hitPart.ComponentId || coverage.IsDestroyed)
                continue;

            // Coverage check — does the hit land on the covered area?
            if (rng.NextDouble() > coverage.CoveragePercent)
                continue;

            // Damage reduction based on thickness
            double reduction = coverage.ThicknessAtPart * 100.0;
            double absorbed = Math.Min(remainingDamage, reduction);
            remainingDamage -= absorbed;

            // Durability loss from the hit
            float durabilityLoss = (float)(strikeIntensity * 0.1 + weaponSurfaceHardness * 0.05);
            float newDurability = Math.Max(0f, coverage.Durability - durabilityLoss);
            coverage.Durability = newDurability;

            if (newDurability <= 0f)
            {
                // Armour part broken
                result.BreakEntries.Add(new ArmourBreakEntry
                {
                    BrokenPartId = coverage.ItemPartId,
                    ArmourItemId = new EntityId(Guid.Empty),
                    MaterialId = Guid.Empty,
                    ExposedBodyParts = new List<EntityId> { coverage.BodyPartId }
                });
            }

            if (remainingDamage <= 0.0)
                break;
        }

        result.DamageAfterArmour = Math.Max(0.0, remainingDamage);
        return result;
    }
}
