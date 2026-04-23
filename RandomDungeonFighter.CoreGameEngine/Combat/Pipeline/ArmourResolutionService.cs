using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Result of armour resolution for a single hit.
/// Pure calculation — no side effects applied.
/// </summary>
public sealed class ArmourResolutionResult
{
    /// <summary>Damage remaining after armour reduction.</summary>
    public double DamageAfterArmour { get; set; }

    /// <summary>Per-coverage durability loss to apply after the pipeline (single owner).</summary>
    public List<ArmourDurabilityDelta> DurabilityDeltas { get; } = new();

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
    /// Maps armour thickness in metres to maximum damage absorbed from a single strike layer.
    /// Kept in one place so tuning matches <see cref="Physical.Equipment.ArmourCoverageBuilder"/>
    /// thickness semantics (metres after material scaling).
    /// </summary>
    private const double DamageAbsorptionPerMetreThickness = 100.0;

    /// <summary>
    /// Resolves armour protection for a hit on the specified body part.
    /// Iterates worn items outermost-first, each absorbing damage proportional to coverage and thickness.
    /// </summary>
    /// <param name="hitPart">The body part that was hit.</param>
    /// <param name="rawDamage">Incoming raw damage before armour reduction.</param>
    /// <param name="strikeIntensity">Force/intensity of the strike (affects durability loss).</param>
    /// <param name="weaponSurfaceHardness">Hardness of the striking weapon surface.</param>
    /// <param name="layers">Armour layers (outermost last in list) with owning item and coverage rows.</param>
    /// <param name="rng">Random number generator for coverage hit chance.</param>
    /// <returns>Resolution result with remaining damage and any break entries.</returns>
    public ArmourResolutionResult Resolve(
        BodyPartComponent hitPart,
        double rawDamage,
        double strikeIntensity,
        double weaponSurfaceHardness,
        IReadOnlyList<ArmourWornLayer>? layers,
        Random rng)
    {
        var result = new ArmourResolutionResult { DamageAfterArmour = rawDamage };

        if (layers == null || layers.Count == 0)
            return result;

        var remainingDamage = rawDamage;

        // Process armour layers covering the hit body part (outermost first)
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            var layer = layers[i];
            var coverage = layer.Coverage;

            if (coverage.BodyPartId != hitPart.ComponentId || coverage.IsDestroyed)
                continue;

            // Coverage check — does the hit land on the covered area?
            if (rng.NextDouble() > coverage.CoveragePercent)
                continue;

            // Damage reduction based on thickness (metres) and tuning constant
            double reduction = coverage.ThicknessAtPart * DamageAbsorptionPerMetreThickness;
            double absorbed = Math.Min(remainingDamage, reduction);
            remainingDamage -= absorbed;

            // Durability loss from the hit (reported only — applied in CombatOutcomeProcessor)
            float durabilityLoss = (float)(strikeIntensity * 0.1 + weaponSurfaceHardness * 0.05);
            float durabilityBefore = coverage.Durability;
            float newDurability = Math.Max(0f, durabilityBefore - durabilityLoss);

            result.DurabilityDeltas.Add(new ArmourDurabilityDelta
            {
                ArmourItemId = layer.ArmourItemId,
                ItemPartId = coverage.ItemPartId,
                BodyPartId = coverage.BodyPartId,
                DurabilityLoss = durabilityLoss
            });

            if (newDurability <= 0f)
            {
                result.BreakEntries.Add(new ArmourBreakEntry
                {
                    BrokenPartId = coverage.ItemPartId,
                    ArmourItemId = layer.ArmourItemId,
                    MaterialId = layer.MaterialId,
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
