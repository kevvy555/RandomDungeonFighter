using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Builds <see cref="ArmourPartCoverage"/> entries for an armour item and sets them
/// on the <see cref="ItemInstance.ArmourCoverage"/> list.
/// <para>
/// Coverage is computed from the volume ratio of the armour part to the body part.
/// Thickness comes from <see cref="PartDef.Thickness"/> scaled by material category
/// (Light=17%, Medium=50%, Heavy=100% of base thickness).
/// Max durability uses: <c>MaterialDurability * (Thickness + Mass * 0.1) * DurabilityConstant</c>.
/// </para>
/// Call <see cref="BuildCoverage"/> after a successful <see cref="EquipService.Equip"/> call.
/// </summary>
public sealed class ArmourCoverageBuilder
{
    /// <summary>
    /// Tuning constant for the durability formula.
    /// Produces: iron plate ~28 (~187 hits), leather ~6 (~40 hits), cloth ~0.8 (~5 hits).
    /// </summary>
    public const double DurabilityConstant = 50.0;

    private readonly IDefinitionStore _defs;

    public ArmourCoverageBuilder(IDefinitionStore defs)
    {
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
    }

    /// <summary>
    /// Builds armour coverage for the given item against the target body part.
    /// Sets <see cref="ItemInstance.ArmourCoverage"/> on the item instance.
    /// </summary>
    /// <param name="armourItem">The armour item instance (must have at least one part).</param>
    /// <param name="bodyPart">The body part this armour is equipped on.</param>
    /// <returns>True if coverage was built successfully; false if definitions were missing.</returns>
    public bool BuildCoverage(ItemInstance armourItem, BodyPartComponent bodyPart, EntityId? itemPartId = null)
    {
        if (armourItem is null || bodyPart is null)
            return false;

        if (!armourItem.Parts.TryGetValue(itemPartId ?? armourItem.RootPartId, out var rootPart))
            return false;

        if (!_defs.TryGetPart(rootPart.DefinitionId, out var partDef))
            return false;

        if (!_defs.TryGetMaterial(rootPart.MaterialId, out var materialDef))
            return false;

        if(partDef.Thickness<=0||rootPart.Durability.Current01<=0)return false;
        var previous=armourItem.ArmourCoverage?.Where(c=>c.ItemPartId==rootPart.PartId).ToArray();
        var condition=previous is {Length:>0}
            ?previous.Min(c=>c.MaxDurability>0?c.Durability/c.MaxDurability:0)
            :(float)rootPart.Durability.Current01;
        var coveragePercent = ComputeCoveragePercent(partDef, bodyPart);
        var effectiveThickness = partDef.Thickness * MaterialThicknessScale(materialDef.CategoryGroup);
        var maxDurability = ComputeMaxDurability(materialDef, effectiveThickness, rootPart.HasDensityResolver?rootPart.Mass:rootPart.Volume*materialDef.BaseProps.Density);

        var coverage = new ArmourPartCoverage
        {
            ItemPartId = rootPart.ComponentId,
            BodyPartId = bodyPart.ComponentId,
            CoveragePercent = coveragePercent,
            ThicknessAtPart = (float)effectiveThickness,
            Durability = (float)(maxDurability*Math.Clamp(condition,0,1)),
            MaxDurability = (float)maxDurability
        };

        armourItem.ArmourCoverage ??= new List<ArmourPartCoverage>();
        // Re-equipping cannot restore durability or retain duplicate stale body mappings.
        armourItem.ArmourCoverage.RemoveAll(c=>c.ItemPartId==rootPart.PartId);
        armourItem.ArmourCoverage.Add(coverage);

        return true;
    }

    /// <summary>
    /// Returns a thickness scaling factor based on material category group.
    /// PartDef.Thickness defines the base for heavy (plate) armour.
    /// Lighter materials are thinner even when shaped into the same armour form.
    /// </summary>
    private static double MaterialThicknessScale(MaterialCategoryGroup group) => group switch
    {
        MaterialCategoryGroup.LightLayer => 0.17,  // cloth: 0.3cm base -> ~0.05cm
        MaterialCategoryGroup.MediumLayer => 0.50,  // leather: 0.3cm base -> ~0.15cm
        MaterialCategoryGroup.HeavyLayer => 1.0,    // plate: 0.3cm base -> 0.3cm
        _ => 1.0
    };

    /// <summary>
    /// Computes coverage percentage as the ratio of armour part volume to body part volume,
    /// clamped to [0, 1].
    /// </summary>
    private static float ComputeCoveragePercent(PartDef armourPartDef, BodyPartComponent bodyPart)
    {
        var armourVolume = armourPartDef.DefaultWidth * armourPartDef.DefaultHeight * armourPartDef.DefaultDepth;
        var bodyVolume = bodyPart.Volume;

        if (bodyVolume <= 0.0)
            return 1.0f;

        var ratio = armourVolume / bodyVolume;
        return (float)Math.Clamp(ratio, 0.0, 1.0);
    }

    /// <summary>
    /// Computes max durability: <c>MaterialDurability * (Thickness + Mass * 0.1) * K</c>.
    /// This formula narrows the gap between heavy and light armour compared to a pure
    /// multiplicative approach, producing sensible hit counts across all material types.
    /// </summary>
    private static double ComputeMaxDurability(MaterialDef materialDef, double thickness, double armourPartMass)
    {
        var materialDurability = materialDef.BaseProps.Durability;
        var massContribution = Math.Max(armourPartMass, 0.0) * 0.1;
        var durability = materialDurability * (thickness + massContribution) * DurabilityConstant;
        return Math.Max(durability, 0.01);
    }
}
