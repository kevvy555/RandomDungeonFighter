using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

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
    /// Maps material SI properties into voxel resistance. Resistance scales with voxel mass
    /// and material toughness so dense/strong ores require many more swings from baseline tools.
    /// </summary>
    private const double OreResistanceScale = 10.0;

    /// <summary>
    /// Base swing interval (seconds) when AttackSpeedFactor == 1.0.
    /// Faster weapons reduce this; slower weapons increase it.
    /// </summary>
    private const double BaseSwingInterval = 1.1;

    /// <summary>Minimum allowed interval to prevent spam.</summary>
    private const double MinSwingInterval = 0.35;

    /// <summary>Maximum interval so slow weapons are still usable.</summary>
    private const double MaxSwingInterval = 4.0;

    /// <summary>
    /// Converts combat-scale weapon damage into mining fracture work.
    /// </summary>
    private const double MiningDamageScale = 0.0024;

    public MiningDamageService(IDefinitionStore defs, IDerivedStatsService derived)
    {
        _defs = defs;
        _derived = derived;
    }

    /// <summary>
    /// Computes the total hit points a voxel of the given material should have.
    /// </summary>
    public double ComputeOreResistance(DefinitionId materialId)
    {
        var mat = ResolveMaterialStrict(materialId);

        var p = mat.BaseProps;
        var voxelMassKg = p.Density * WorldLayoutConstants.VoxelVolumeCubicMetres;
        var structuralFactor = 0.25 + (p.StructuralStrength * 2.75);
        var durabilityFactor = 0.25 + (p.Durability * 1.75);
        var resistance = OreResistanceScale
            * Math.Max(1e-9, voxelMassKg)
            * Math.Max(0.1, structuralFactor)
            * Math.Max(0.1, durabilityFactor);
        return Math.Max(1.0, resistance);
    }

    /// <summary>
    /// Computes how much damage a single mining swing deals, based on the
    /// wielded weapon's derived stats and the character's strength.
    /// </summary>
    /// <param name="injuryStrengthMultiplier">Injury strength multiplier (1.0 = uninjured).</param>
    public double ComputeSwingDamage(ItemInstance weapon, ICreatureStats wielder, double injuryStrengthMultiplier = 1.0)
        => ComputeSwingDamage(weapon, wielder, contactPartId: null, injuryStrengthMultiplier);

    /// <summary>
    /// Computes swing damage using the resolved striking part when available.
    /// Finishing parts generally yield higher transfer than structural fallback parts.
    /// </summary>
    public double ComputeSwingDamage(
        ItemInstance weapon,
        ICreatureStats wielder,
        EntityId? contactPartId,
        double injuryStrengthMultiplier = 1.0)
    {
        var stats = _derived.ComputeItem(weapon, wielder, _defs);
        var baseDamage = stats.DamagePotential;
        if (contactPartId.HasValue
            && stats.DamagePotentialByPart is not null
            && stats.DamagePotentialByPart.TryGetValue(contactPartId.Value, out var profile))
        {
            baseDamage = profile.Damage;
        }

        // Mining uses a much smaller energy transfer than creature combat.
        var strengthMul = Math.Max(0.0, wielder.Strength / 50.0 * Math.Max(0.0, injuryStrengthMultiplier));
        var damage = baseDamage * strengthMul * MiningDamageScale;
        return Math.Max(0.0, damage);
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
    /// in the weapon stress system.
    /// </summary>
    public double GetOreHardness(DefinitionId materialId)
    {
        var mat = ResolveMaterialStrict(materialId);
        return Math.Max(0.1, mat.BaseProps.StructuralStrength);
    }

    private MaterialDef ResolveMaterialStrict(DefinitionId materialId)
    {
        if (string.IsNullOrWhiteSpace(materialId.Value))
            throw new InvalidOperationException("Mining material id is missing.");

        var mat = _defs.GetAllMaterials().FirstOrDefault(m => m.Id == materialId);
        if (mat is null)
            throw new InvalidOperationException($"Unknown mining material '{materialId.Value}'.");

        return mat;
    }
}
