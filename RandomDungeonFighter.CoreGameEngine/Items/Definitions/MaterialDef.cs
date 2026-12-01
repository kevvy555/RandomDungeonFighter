using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Min/max range for a per-material mining stat (purity or yield), both on a 0.0–1.0 scale.
    /// </summary>
    public sealed record MiningStatRange(double Min, double Max);

    public sealed record MaterialDef(
        DefinitionId Id,
        string DisplayName,
        MaterialProps BaseProps,
        MaterialCategory Category = MaterialCategory.Raw,
        string? IconPath = null,
        uint MapColor = 0,                          // Packed ARGB colour for the 2D tile map (0 = use default)
        MiningStatRange? MiningPurityRange = null,  // Per-material purity range override. Null = use service default.
        MiningStatRange? MiningYieldRange = null,    // Per-material yield range override (0.0–1.0). Null = use service default.
        float WorldRarity = 1.0f,                    // World rarity (0 = never, 1 = common, higher = rarer). Used to scale vein occurrence.
        MaterialCategoryGroup CategoryGroup = MaterialCategoryGroup.LightLayer,  // Wear-layer category group (Phase 6)
        int SlotsConsumed = 1,                       // Wear slots consumed when equipped (Phase 6)
        int LayerOrder = 1)
    {
        // Explicit SI density for physical catalogue measurements. BaseProps retains
        // its historical economy units until the resource migration is complete.
        public double? PhysicalDensityKgPerM3 { get; init; }
    }                          // Layer ordering integer for equip/unequip validation (Phase 6)

    /// <summary>
    /// Base material properties (Stage 1 spec - updated to include Stability and InherentEssence).
    /// </summary>
    public sealed record MaterialProps(
        double Density,
        double StructuralStrength,
        double Durability,
        double Flexibility,
        double MagicalAffinity,
        double MagicalConductivity,
        double Stability,
        double InherentEssence);
}
