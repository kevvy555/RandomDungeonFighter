using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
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

    /// <summary>Per-coverage durability loss to apply after the pipeline (single owner).</summary>
    public List<ArmourDurabilityDelta> DurabilityDeltas { get; } = new();

    /// <summary>Armour parts broken during this resolution.</summary>
    public List<ArmourBreakEntry> BreakEntries { get; } = new();

    /// <summary>Layers where the hit missed covered armour (partial coverage bypass).</summary>
    public int PartialCoverageBypassCount { get; set; }
}

/// <summary>
/// Resolves worn armour at the hit location, calculates damage reduction and durability loss,
/// and reports breaks via <see cref="ArmourBreakEntry"/>.
/// Pure calculation — does NOT create scrap or update equipment state.
/// </summary>
public sealed class ArmourResolutionService
{
    private const double DamageAbsorptionPerThicknessStrength = 100.0;

    private const double WeaponMassWearScale = 0.35;
    private const double WeaponContactVolumeWearScale = 500.0;
    private const double WeaponHardnessWearScale = 0.25;

    private const double ArmourThicknessWearScale = 100.0;
    private const double ArmourMassWearResistanceScale = 0.25;

    // Tuned for meter-scale armour definitions so durability degrades progressively.
    private const double ArmourWearGlobalScale = 0.08;
    private const double MinimumArmourWearPerHit = 0.01;
    private const double MaximumArmourWearPerHit = 12.0;

    /// <summary>
    /// Resolves armour protection for a hit on the specified body part.
    /// Iterates worn items outermost-first.
    /// </summary>
    public ArmourResolutionResult Resolve(
        BodyPartComponent hitPart,
        DamagePacket damage,
        IReadOnlyList<ArmourWornLayer>? layers,
        Random rng)
    {
        var rawDamage = damage.RawDamage;
        var result = new ArmourResolutionResult { DamageAfterArmour = rawDamage };

        if (layers == null || layers.Count == 0)
            return result;

        var remainingDamage = rawDamage;
        var strikeIntensity = damage.StrikeIntensity;
        var weaponSurfaceHardness = damage.WeaponSurfaceHardness;
        var weaponMass = damage.WeaponMass;
        var weaponContactVolume = damage.WeaponContactVolume;

        for (var i = layers.Count - 1; i >= 0; i--)
        {
            var layer = layers[i];
            var coverage = layer.Coverage;

            if (coverage.BodyPartId != hitPart.ComponentId || coverage.IsDestroyed)
                continue;

            if (rng.NextDouble() > coverage.CoveragePercent)
            {
                result.PartialCoverageBypassCount++;
                continue;
            }

            var thicknessMetres = ArmourThickness.ToMetres(coverage.ThicknessAtPart);
            var materialStrength = coverage.MaterialStructuralStrength > 0
                ? coverage.MaterialStructuralStrength
                : 0.1;
            materialStrength = Math.Max(materialStrength, 0.1);

            var materialDurability = coverage.MaterialDurability > 0
                ? coverage.MaterialDurability
                : 0.1;
            materialDurability = Math.Max(materialDurability, 0.1);

            var armourMass = Math.Max(coverage.ArmourMassAtPart, 0.0);
            var maxDur = Math.Max(coverage.MaxDurability, 0.0001f);
            var conditionFactor = Math.Clamp(coverage.Durability / maxDur, 0.0, 1.0);

            if (conditionFactor <= 0.0)
                continue;

            var volumeSupport = 1.0 + Math.Sqrt(armourMass) * 0.15;
            var protectionRating = thicknessMetres * materialStrength * volumeSupport * conditionFactor
                * DamageAbsorptionPerThicknessStrength;

            var absorbed = Math.Min(remainingDamage, protectionRating);
            remainingDamage -= absorbed;

            var impactLoad = rawDamage * Math.Max(strikeIntensity, 0.1)
                * (1.0 + weaponMass * WeaponMassWearScale)
                * (1.0 + weaponContactVolume * WeaponContactVolumeWearScale)
                * (1.0 + weaponSurfaceHardness * WeaponHardnessWearScale);

            var armourWearResistance = materialDurability * materialStrength
                * (1.0 + thicknessMetres * ArmourThicknessWearScale)
                * (1.0 + armourMass * ArmourMassWearResistanceScale);

            var durabilityLoss = impactLoad / Math.Max(armourWearResistance, 0.1) * ArmourWearGlobalScale;
            durabilityLoss = Math.Clamp(durabilityLoss, MinimumArmourWearPerHit, MaximumArmourWearPerHit);

            var durabilityBefore = coverage.Durability;
            var newDurability = Math.Max(0f, durabilityBefore - (float)durabilityLoss);

            result.DurabilityDeltas.Add(new ArmourDurabilityDelta
            {
                ArmourItemId = layer.ArmourItemId,
                ItemPartId = coverage.ItemPartId,
                BodyPartId = coverage.BodyPartId,
                DurabilityLoss = (float)durabilityLoss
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
