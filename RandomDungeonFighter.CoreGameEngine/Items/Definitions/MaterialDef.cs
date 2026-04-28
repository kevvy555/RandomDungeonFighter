using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Min/max range for a per-material mining stat (purity or yield), both on a 0.0–1.0 scale.
    /// </summary>
    public sealed record MiningStatRange(double Min, double Max);

    /// <summary>
    /// The definition of a material, which determines the base properties of parts and items made from it, as well as various gameplay effects such as mining stat ranges and world rarity. Loaded from definitions JSON / seed data.
    /// </summary>
    /// <param name="Id">The unique identifier for the material.</param>
    /// <param name="DisplayName">The display name of the material.</param>
    /// <param name="BaseProps">The base properties of the material.</param>
    /// <param name="Category">The category of the material.</param>
    /// <param name="IconPath">The path to the icon representing the material.</param>
    /// <param name="MapColor">The color used for the material on the map.</param>
    /// <param name="MiningPurityRange">The range of mining purity for the material.</param>
    /// <param name="MiningYieldRange">The range of mining yield for the material.</param>
    /// <param name="WorldRarity">The rarity of the material in the world.</param>
    /// <param name="CategoryGroup">The category group of the material.</param>
    /// <param name="SlotsConsumed">The number of slots consumed by the material.</param>
    /// <param name="LayerOrder">The layer order of the material.</param>
    /// <param name="StructuralSwatchSprites">The structural swatch sprites for the material.</param>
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
        int LayerOrder = 1,                          // Layer ordering integer for equip/unequip validation (Phase 6)
        /// <summary>
        /// Optional structural part swatches (e.g. armour / handle metal look). When multiple entries exist,
        /// one is chosen deterministically from the part instance id. Loaded from definitions JSON / seed data.
        /// </summary>
        IReadOnlyList<SpriteRef>? StructuralSwatchSprites = null);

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
