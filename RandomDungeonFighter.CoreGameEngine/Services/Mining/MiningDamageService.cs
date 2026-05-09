using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Services.Mining;

/// <summary>
/// Computes mining-related damage values: ore resistance, swing damage,
/// swing interval, and ore hardness for the structural stress system.
/// </summary>
public sealed class MiningDamageService
{
    private readonly IDefinitionStore _defs;
    private readonly IDerivedStatsService _derived;

    /// <summary>
    /// Global scaling constant that maps material property products into
    /// hit-point ranges that feel right relative to weapon DamagePotential.
    /// Formula: OreResistanceScale * Density * StructuralStrength * sqrt(Durability)
    /// Tuned so that a mid-tier iron weapon (~19 DamagePotential) breaks dirt in 1 hit
    /// and granite in ~15 hits.
    /// </summary>
    private const double OreResistanceScale = 150.0;

    /// <summary>
    /// Base swing interval (seconds) when AttackSpeedFactor == 1.0.
    /// Faster weapons reduce this; slower weapons increase it.
    /// </summary>
    private const double BaseSwingInterval = 0.35;

    /// <summary>Minimum allowed interval to prevent spam.</summary>
    private const double MinSwingInterval = 0.08;

    /// <summary>Maximum interval so slow weapons are still usable.</summary>
    private const double MaxSwingInterval = 1.5;

    public MiningDamageService(IDefinitionStore defs, IDerivedStatsService derived)
    {
        _defs = defs;
        _derived = derived;
    }

    /// <summary>
    /// Computes the total hit points a voxel of the given material should have.
    /// Returns 1.0 if the material is unknown (instant break).
    /// </summary>
    public double ComputeOreResistance(DefinitionId materialId)
    {
        if (!_defs.TryGetMaterial(materialId, out var mat))
            return 1.0;

        var p = mat.BaseProps;
        var resistance = OreResistanceScale * p.Density * p.StructuralStrength * Math.Sqrt(p.Durability);
        return Math.Max(1.0, resistance);
    }

    /// <summary>
    /// Computes how much damage a single mining swing deals, based on the
    /// wielded weapon's derived stats and the character's strength.
    /// </summary>
    /// <param name="injuryStrengthMultiplier">Injury strength multiplier (1.0 = uninjured).</param>
    public double ComputeSwingDamage(ItemInstance weapon, ICreatureStats wielder, double injuryStrengthMultiplier = 1.0)
    {
        var stats = _derived.ComputeItem(weapon, wielder, _defs);
        // Strength multiplier: linear scale where 10 str = 1.0x; injuries scale effective strength.
        var strengthMul = Math.Max(0.1, wielder.Strength / 10.0 * Math.Max(0.0, injuryStrengthMultiplier));
        return Math.Max(0.1, stats.DamagePotential * strengthMul);
    }

    /// <summary>
    /// Computes the time in seconds between mining swings, derived from
    /// the weapon's attack speed factor.
    /// </summary>
    public float ComputeSwingInterval(ItemInstance weapon, ICreatureStats wielder)
    {
        var stats = _derived.ComputeItem(weapon, wielder, _defs);
        var interval = BaseSwingInterval / Math.Max(0.01, stats.AttackSpeedFactor);
        return (float)Math.Clamp(interval, MinSwingInterval, MaxSwingInterval);
    }

    /// <summary>
    /// Returns the ore's structural strength for use as <c>TargetHardnessMultiplier</c>
    /// in the weapon stress system. Returns 1.0 if unknown.
    /// </summary>
    public double GetOreHardness(DefinitionId materialId)
    {
        if (!_defs.TryGetMaterial(materialId, out var mat))
            return 1.0;
        return Math.Max(0.1, mat.BaseProps.StructuralStrength);
    }
}
