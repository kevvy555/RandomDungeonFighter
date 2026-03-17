using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions
{
    /// <summary>
    /// Example processing recipes for Stage 1 material processing.
    /// These demonstrate the proper structure and parameters for each process type.
    /// In a real implementation, these would be loaded from JSON or a database.
    /// </summary>
    public static class ExampleProcessingRecipes
    {
        /// <summary>
        /// Example: Casting molten iron into iron ingots (Liquid → Solid)
        /// </summary>
        public static ProcessingRecipeDef CastIronIngot => new(
            Id: new DefinitionId("recipe_cast_iron_ingot"),
            DisplayName: "Cast Iron Ingot",
            ProcessType: ProcessType.Thermal,
            InputMaterialId: new DefinitionId("mat_molten_iron"),
            RequiredInputState: MaterialState.Liquid,
            MinProcessedTier: 1,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_iron_ingot"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 1.0,
                AddTags: ProcessingTag.None),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_slag"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 0.05,
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 200.0,
                H_opt: 400.0,
                H_max: 700.0));

        /// <summary>
        /// Example: Purifying an iron ingot into a refined iron ingot, waste is iron impurities
        /// </summary>
        public static ProcessingRecipeDef PurifyIronIngot => new(
            Id: new DefinitionId("recipe_purify_iron_ingot"),
            DisplayName: "Purify Iron Ingot",
            ProcessType: ProcessType.Purification,
            InputMaterialId: new DefinitionId("mat_iron_ingot"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 1,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_refined_iron_ingot"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 0.9,
                AddTags: ProcessingTag.Purified),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_iron_impurities"),
                OutputState: MaterialState.Granular,
                QuantityMultiplier: 0.1,
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 600.0,
                H_opt: 900.0,
                H_max: 1100.0));

        /// <summary>
        /// Example: Purifying molten iron into refined iron
        /// </summary>
        public static ProcessingRecipeDef PurifyMoltenIron => new(
            Id: new DefinitionId("recipe_purify_molten_iron"),
            DisplayName: "Purify Molten Iron",
            ProcessType: ProcessType.Purification,
            InputMaterialId: new DefinitionId("mat_molten_iron"),
            RequiredInputState: MaterialState.Liquid,
            MinProcessedTier: 1,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_molten_iron"),
                OutputState: MaterialState.Liquid,
                QuantityMultiplier: 0.9,  // 10% loss to waste
                AddTags: ProcessingTag.Purified),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_slag"),
                OutputState: MaterialState.Granular,
                QuantityMultiplier: 0.1,
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 1000.0,
                H_opt: 1200.0,
                H_max: 1400.0));

        /// <summary>
        /// Example: Crushing iron ore (Solid → Granular)
        /// </summary>
        public static ProcessingRecipeDef CrushIronOre => new(
            Id: new DefinitionId("recipe_crush_iron_ore"),
            DisplayName: "Crush Iron Ore",
            ProcessType: ProcessType.Mechanical,
            InputMaterialId: new DefinitionId("mat_iron_ore"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 0,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_iron_ore_powder"),
                OutputState: MaterialState.Granular,
                QuantityMultiplier: 1.0,
                AddTags: ProcessingTag.None),
            MechanicalForceThreshold: 100.0);

        /// <summary>
        /// Example: Smelting iron ore powder (Granular → Liquid)
        /// </summary>
        public static ProcessingRecipeDef SmeltIronOrePowder => new(
            Id: new DefinitionId("recipe_smelt_iron_ore_powder"),
            DisplayName: "Smelt Iron Ore Powder",
            ProcessType: ProcessType.Thermal,
            InputMaterialId: new DefinitionId("mat_iron_ore_powder"),
            RequiredInputState: MaterialState.Granular,
            MinProcessedTier: 0,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_molten_iron"),
                OutputState: MaterialState.Liquid,
                QuantityMultiplier: 1.0,  // Yield drives primary/waste split dynamically
                AddTags: ProcessingTag.None),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_slag"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 1.0,  // Waste fraction = (1 - yield)
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 600.0,
                H_opt: 800.0,
                H_max: 1200.0));

        /// <summary>
        /// Example: Smelting iron ore (Granular → Liquid)
        /// </summary>
        public static ProcessingRecipeDef SmeltIronOre => new(
            Id: new DefinitionId("recipe_smelt_iron_ore"),
            DisplayName: "Smelt Iron Ore",
            ProcessType: ProcessType.Thermal,
            InputMaterialId: new DefinitionId("mat_iron_ore"),
            RequiredInputState: MaterialState.Granular,
            MinProcessedTier: 0,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_molten_iron"),
                OutputState: MaterialState.Liquid,
                QuantityMultiplier: 1.0,  // Yield drives primary/waste split dynamically
                AddTags: ProcessingTag.None),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_slag"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 1.0,  // Waste fraction = (1 - yield)
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 600.0,
                H_opt: 800.0,
                H_max: 1200.0));

        /// <summary>
        /// Example: Purifying mithril (requires Tier ≥ 1)
        /// </summary>
        public static ProcessingRecipeDef PurifyMithril => new(
            Id: new DefinitionId("recipe_purify_mithril"),
            DisplayName: "Purify Mithril",
            ProcessType: ProcessType.Purification,
            InputMaterialId: new DefinitionId("mat_mithril"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 1,  // Must be processed at least once
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_mithril_pure"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 0.9,
                AddTags: ProcessingTag.Purified),
            WasteOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_impurities"),
                OutputState: MaterialState.Granular,
                QuantityMultiplier: 0.1,
                AddTags: ProcessingTag.Waste,
                IsWasteOutput: true),
            HeatWindow: new HeatWindowDef(
                H_min: 1000.0,
                H_opt: 1400.0,
                H_max: 1800.0));

        /// <summary>
        /// Example: Stabilizing dragonbone
        /// </summary>
        public static ProcessingRecipeDef StabilizeDragonbone => new(
            Id: new DefinitionId("recipe_stabilize_dragonbone"),
            DisplayName: "Stabilize Dragonbone",
            ProcessType: ProcessType.Stabilisation,
            InputMaterialId: new DefinitionId("mat_dragonbone"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 0,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_dragonbone_stabilized"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 1.0,
                AddTags: ProcessingTag.Stabilized),
            StabilityIncrease: 25.0);  // +25 Stability

        /// <summary>
        /// Example: Extracting essence from crystal
        /// </summary>
        public static ProcessingRecipeDef ExtractCrystalEssence => new(
            Id: new DefinitionId("recipe_extract_crystal_essence"),
            DisplayName: "Extract Crystal Essence",
            ProcessType: ProcessType.Extraction,
            InputMaterialId: new DefinitionId("mat_crystal"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 0,
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_essence_energy"),
                OutputState: MaterialState.Energy,
                QuantityMultiplier: 1.0,  // Output based on InherentEssence
                AddTags: ProcessingTag.None),
            ByproductOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_crystal_drained"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 1.0,
                AddTags: ProcessingTag.Drained),
            ExtractionEfficiency: 0.8);  // Extract 80% of InherentEssence



        /// <summary>
        /// Example: Advanced recipe with custom magic parameters
        /// </summary>
        public static ProcessingRecipeDef ForgeStarsteelWithMagic => new(
            Id: new DefinitionId("recipe_forge_starsteel"),
            DisplayName: "Forge Starsteel (Advanced Magic)",
            ProcessType: ProcessType.Thermal,
            InputMaterialId: new DefinitionId("mat_mithril"),
            RequiredInputState: MaterialState.Solid,
            MinProcessedTier: 2,  // Requires significant pre-processing
            PrimaryOutput: new ProcessingOutputDef(
                MaterialId: new DefinitionId("mat_starsteel_forged"),
                OutputState: MaterialState.Solid,
                QuantityMultiplier: 0.95,
                AddTags: ProcessingTag.None),
            HeatWindow: new HeatWindowDef(
                H_min: 2000.0,
                H_opt: 2500.0,
                H_max: 3000.0),
            RecipeMagicOverrides: new MagicAugmentationParams(
                DiminishingReturnsExponent: 0.6,           // Slightly better returns
                VarianceMultiplier: 0.2,                   // Higher variance
                DestabilisationRiskMultiplier: 0.15,       // Higher risk
                CatastrophicRiskMultiplier: 0.02,          // Double catastrophic risk
                CatastrophicRiskExponent: 2.5,             // Even more superlinear
                MaxModifiersAffectedBase: 3.0));           // Can affect more modifiers
    }

    /// <summary>
    /// Example processing stations with different magic parameters.
    /// </summary>
    public static class ExampleProcessingStations
    {
        /// <summary>
        /// Basic forge - supports Thermal and Purification
        /// </summary>
        public static ProcessingStationDef BasicForge => new(
            Id: new DefinitionId("station_basic_forge"),
            DisplayName: "Basic Forge",
            SupportedProcessTypes: new[] { ProcessType.Thermal, ProcessType.Purification },
            MagicParams: MagicAugmentationParams.Default,
            BaseEfficiencyMultiplier: 1.0,
            MaxHeatCapacity: 1500.0);

        /// <summary>
        /// Advanced arcane forge - better magic handling
        /// </summary>
        public static ProcessingStationDef ArcaneForge => new(
            Id: new DefinitionId("station_arcane_forge"),
            DisplayName: "Arcane Forge",
            SupportedProcessTypes: new[] { ProcessType.Thermal, ProcessType.Purification, ProcessType.Stabilisation },
            MagicParams: new MagicAugmentationParams(
                DiminishingReturnsExponent: 0.55,          // Better magic efficiency
                VarianceMultiplier: 0.1,                   // Lower variance (more controlled)
                DestabilisationRiskMultiplier: 0.08,       // Lower destabilisation risk
                CatastrophicRiskMultiplier: 0.008,         // Lower catastrophic risk
                MaxModifiersAffectedBase: 2.5),
            BaseEfficiencyMultiplier: 1.2,                 // 20% better base efficiency
            MaxHeatCapacity: 3000.0);

        /// <summary>
        /// Essence extractor - specialized for extraction only
        /// </summary>
        public static ProcessingStationDef EssenceExtractor => new(
            Id: new DefinitionId("station_essence_extractor"),
            DisplayName: "Essence Extractor",
            SupportedProcessTypes: new[] { ProcessType.Extraction },
            MagicParams: MagicAugmentationParams.Default,  // Magic not applicable to Extraction
            BaseEfficiencyMultiplier: 1.5,                 // 50% better extraction
            MaxHeatCapacity: 0.0);

        /// <summary>
        /// Mechanical press - no heat, mechanical only
        /// </summary>
        public static ProcessingStationDef MechanicalPress => new(
            Id: new DefinitionId("station_mechanical_press"),
            DisplayName: "Mechanical Press",
            SupportedProcessTypes: new[] { ProcessType.Mechanical },
            MagicParams: new MagicAugmentationParams(
                DiminishingReturnsExponent: 0.4,           // Magic less effective on mechanical
                DestabilisationRiskMultiplier: 0.05),      // Lower risk for simple processes
            BaseEfficiencyMultiplier: 1.0,
            MaxHeatCapacity: 0.0);
    }
}
