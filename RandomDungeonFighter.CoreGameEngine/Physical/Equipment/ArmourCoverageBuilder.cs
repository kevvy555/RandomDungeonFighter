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
/// Coverage uses armour part volume vs body part volume. Thickness comes from
/// <see cref="PartDef.Thickness"/> in millimetres, optionally scaled by material wear-layer category.
/// </para>
/// Call <see cref="BuildCoverage"/> after a successful <see cref="EquipService.Equip"/> call.
/// </summary>
public sealed class ArmourCoverageBuilder
{
    public const double MinimumBodyPartVolume = 0.0001;

    /// <summary>
    /// Tuning constant for the durability formula.
    /// </summary>
    // Meter-scale armour dimensions need a larger base so durability spans multiple hits.
    public const double DurabilityConstant = 5000.0;

    public const double ThicknessProtectionScale = 100.0;

    public const double ArmourMassWearResistanceScale = 0.25;

    private readonly IDefinitionStore _defs;

    public ArmourCoverageBuilder(IDefinitionStore defs)
    {
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
    }

    /// <summary>
    /// Builds armour coverage for the given item against the target body part.
    /// Sets <see cref="ItemInstance.ArmourCoverage"/> on the item instance.
    /// </summary>
    public bool BuildCoverage(ItemInstance armourItem, BodyPartComponent bodyPart)
    {
        if (armourItem is null || bodyPart is null)
            return false;

        if (!armourItem.Parts.TryGetValue(armourItem.RootPartId, out var rootPart))
            return false;

        if (!_defs.TryGetPart(rootPart.DefinitionId, out var partDef))
            return false;

        if (!_defs.TryGetMaterial(rootPart.MaterialId, out var materialDef))
            return false;

        var armourVolume = partDef.DefaultWidth * partDef.DefaultHeight * partDef.DefaultDepth;
        var coveragePercent = ComputeCoveragePercent(armourVolume, bodyPart.Volume);

        var thicknessMm = (float)Math.Max(
            partDef.Thickness * MaterialThicknessScale(materialDef.CategoryGroup),
            ArmourThickness.MinimumMillimetres);

        var density = materialDef.BaseProps.Density;
        var structural = materialDef.BaseProps.StructuralStrength;
        var durabilityProp = materialDef.BaseProps.Durability;

        var armourMass = armourVolume * density;
        var thicknessMetres = ArmourThickness.ToMetres(thicknessMm);
        var volumeSupportSnapshot = 1.0 + Math.Sqrt(Math.Max(armourMass, 0.0)) * 0.15;

        var protectionRating = thicknessMetres * Math.Max(structural, 0.1) * volumeSupportSnapshot * ThicknessProtectionScale;
        var wearResistance = Math.Max(durabilityProp, 0.1) * Math.Max(structural, 0.1)
            * Math.Max(thicknessMetres, 1e-7)
            * (1.0 + armourMass * ArmourMassWearResistanceScale);

        var maxDurability = ComputeMaxDurability(materialDef, thicknessMetres, rootPart.Mass);

        var coverage = new ArmourPartCoverage
        {
            ItemPartId = rootPart.ComponentId,
            BodyPartId = bodyPart.ComponentId,
            CoveragePercent = coveragePercent,
            ThicknessAtPart = thicknessMm,
            ArmourVolumeAtPart = armourVolume,
            ArmourMassAtPart = armourMass,
            MaterialStructuralStrength = structural,
            MaterialDurability = durabilityProp,
            MaterialDensity = density,
            ProtectionRating = protectionRating,
            WearResistance = wearResistance,
            Durability = (float)maxDurability,
            MaxDurability = (float)maxDurability
        };

        armourItem.ArmourCoverage ??= new List<ArmourPartCoverage>();
        armourItem.ArmourCoverage.RemoveAll(existing =>
            existing.ItemPartId == coverage.ItemPartId &&
            existing.BodyPartId == coverage.BodyPartId);
        armourItem.ArmourCoverage.Add(coverage);

        return true;
    }

    private static double MaterialThicknessScale(MaterialCategoryGroup group) => group switch
    {
        MaterialCategoryGroup.LightLayer => 0.17,
        MaterialCategoryGroup.MediumLayer => 0.50,
        MaterialCategoryGroup.HeavyLayer => 1.0,
        _ => 1.0
    };

    /// <summary>
    /// Coverage fraction from armour volume vs body part volume, clamped to [0, 1].
    /// When body part volume is missing, preserves legacy behaviour (full coverage).
    /// </summary>
    public static float ComputeCoveragePercent(double armourVolume, double bodyPartVolume)
    {
        if (bodyPartVolume <= 0.0)
            return 1.0f;

        var denom = Math.Max(bodyPartVolume, MinimumBodyPartVolume);
        var ratio = armourVolume / denom;
        return (float)Math.Clamp(ratio, 0.0, 1.0);
    }

    private static double ComputeMaxDurability(MaterialDef materialDef, double thicknessMetres, double armourPartMass)
    {
        var materialDurability = materialDef.BaseProps.Durability;
        var massContribution = Math.Max(armourPartMass, 0.0) * 0.1;
        var durability = materialDurability * (thicknessMetres + massContribution) * DurabilityConstant;
        var minimumByLayer = materialDef.CategoryGroup switch
        {
            MaterialCategoryGroup.LightLayer => 15.0,
            MaterialCategoryGroup.MediumLayer => 35.0,
            MaterialCategoryGroup.HeavyLayer => 70.0,
            _ => 25.0
        };
        return Math.Max(durability, minimumByLayer);
    }
}
