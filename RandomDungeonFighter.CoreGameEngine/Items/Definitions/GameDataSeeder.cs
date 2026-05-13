using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Provides seed data for game definitions. Used by GameDefinitionStore
    /// to populate definition files on first run. Once the file exists,
    /// it becomes the authoritative source (hand-editable).
    /// </summary>
    public static class GameDataSeeder
    {
        public static GameDefinitionsDocument CreateSeedDocument()
        {
            return new GameDefinitionsDocument
            {
                Materials = SeedMaterials(),
                Recipes = SeedRecipes(),
                Stations = SeedStations(),
                HardLimits = DefaultHardLimits.Create()
            };
        }

        /// <summary>Single structural UI / item swatch under <c>Images/Items/Parts/Structural/</c>.</summary>
        private static IReadOnlyList<SpriteRef> StructuralSwatch(string fileBaseName) =>
            new[] { new SpriteRef($"Images/Items/Parts/Structural/{fileBaseName}") };

        private static IReadOnlyList<SpriteRef> StructuralSwatchGold() =>
        [
            new SpriteRef("Images/Items/Parts/Structural/Gold1"),
            new SpriteRef("Images/Items/Parts/Structural/Gold2"),
            new SpriteRef("Images/Items/Parts/Structural/Gold3"),
            new SpriteRef("Images/Items/Parts/Structural/Gold4"),
        ];

        private static List<MaterialDef> SeedMaterials()
        {
            // All BaseProps.Density values are SI kilograms per cubic metre (kg/m3).
            return
            [
                // Raw Materials (for processing)
                new MaterialDef(
                    Id: new DefinitionId("mat_iron_ore"),
                    DisplayName: "Iron Ore",
                    BaseProps: new MaterialProps(
                        Density: 5200.0, StructuralStrength: 0.3, Durability: 0.4, Flexibility: 0.1,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.2, Stability: 35.0, InherentEssence: 12.0),
                    IconPath: "01_Raw_Iron_Ore",
                    MapColor: 0xFFAA4422,
                    MiningPurityRange: new MiningStatRange(Min: 0.25, Max: 0.75), // Common ore, moderate purity
                    MiningYieldRange:  new MiningStatRange(Min: 0.30, Max: 0.80),
                    WorldRarity: 1.5f),

                new MaterialDef(
                    Id: new DefinitionId("mat_ogre_bone"),
                    DisplayName: "Ogre Bone",
                    BaseProps: new MaterialProps(
                        Density: 2200.0, StructuralStrength: 0.6, Durability: 0.7, Flexibility: 0.3,
                        MagicalAffinity: 0.4, MagicalConductivity: 0.3, Stability: 55.0, InherentEssence: 28.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "OgreBone",
                    StructuralSwatchSprites: StructuralSwatch("Bone")),

                new MaterialDef(
                    Id: new DefinitionId("mat_sand"),
                    DisplayName: "Sand",
                    BaseProps: new MaterialProps(
                        Density: 1600.0, StructuralStrength: 0.1, Durability: 0.1, Flexibility: 0.0,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 20.0, InherentEssence: 1.0),
                    IconPath: "Sand"),

                // Metals
                new MaterialDef(
                    Id: new DefinitionId("mat_iron"),
                    DisplayName: "Iron",
                    BaseProps: new MaterialProps(
                        Density: 7800.0, StructuralStrength: 0.7, Durability: 0.8, Flexibility: 0.3,
                        MagicalAffinity: 0.2, MagicalConductivity: 0.4, Stability: 60.0, InherentEssence: 5.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Iron")),

                new MaterialDef(
                    Id: new DefinitionId("mat_steel"),
                    DisplayName: "Steel",
                    BaseProps: new MaterialProps(
                        Density: 7900.0, StructuralStrength: 0.9, Durability: 0.9, Flexibility: 0.4,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.3, Stability: 70.0, InherentEssence: 3.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "07_Steel_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Steel")),

                new MaterialDef(
                    Id: new DefinitionId("mat_mithril"),
                    DisplayName: "Mithril",
                    BaseProps: new MaterialProps(
                        Density: 3500.0, StructuralStrength: 1.0, Durability: 1.0, Flexibility: 0.6,
                        MagicalAffinity: 0.8, MagicalConductivity: 0.9, Stability: 80.0, InherentEssence: 25.0),
                    Category: MaterialCategory.Exotic,
                    IconPath: "Mithril",
                    StructuralSwatchSprites: StructuralSwatch("Mithril")),

                // Organic
                new MaterialDef(
                    Id: new DefinitionId("mat_wood_oak"),
                    DisplayName: "Oak Wood",
                    BaseProps: new MaterialProps(
                        Density: 700.0, StructuralStrength: 0.4, Durability: 0.5, Flexibility: 0.5,
                        MagicalAffinity: 0.3, MagicalConductivity: 0.2, Stability: 40.0, InherentEssence: 8.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "Oakwood",
                    StructuralSwatchSprites: StructuralSwatch("OakWood")),

                new MaterialDef(
                    Id: new DefinitionId("mat_wood_ash"),
                    DisplayName: "Ash Wood",
                    BaseProps: new MaterialProps(
                        Density: 650.0, StructuralStrength: 0.5, Durability: 0.6, Flexibility: 0.7,
                        MagicalAffinity: 0.4, MagicalConductivity: 0.3, Stability: 45.0, InherentEssence: 10.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "AshWood",
                    StructuralSwatchSprites: StructuralSwatch("AshWood")),

                new MaterialDef(
                    Id: new DefinitionId("mat_leather"),
                    DisplayName: "Leather",
                    BaseProps: new MaterialProps(
                        Density: 950.0, StructuralStrength: 0.3, Durability: 0.6, Flexibility: 0.8,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.1, Stability: 35.0, InherentEssence: 2.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "Leather",
                    StructuralSwatchSprites: StructuralSwatch("Leather")),

                // Exotic
                new MaterialDef(
                    Id: new DefinitionId("mat_dragonbone"),
                    DisplayName: "Dragon Bone",
                    BaseProps: new MaterialProps(
                        Density: 2500.0, StructuralStrength: 0.8, Durability: 0.9, Flexibility: 0.4,
                        MagicalAffinity: 0.7, MagicalConductivity: 0.6, Stability: 75.0, InherentEssence: 50.0),
                    Category: MaterialCategory.Exotic,
                    IconPath: "DragonBone",
                    StructuralSwatchSprites: StructuralSwatch("Bone")),

                new MaterialDef(
                    Id: new DefinitionId("mat_crystal"),
                    DisplayName: "Crystal",
                    BaseProps: new MaterialProps(
                        Density: 2600.0, StructuralStrength: 0.5, Durability: 0.4, Flexibility: 0.1,
                        MagicalAffinity: 1.0, MagicalConductivity: 1.0, Stability: 30.0, InherentEssence: 100.0),
                    Category: MaterialCategory.Crystal,
                    IconPath: "Crystal"),

                // Processed Materials (outputs from crafting recipes)
                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_iron_ore"),
                    DisplayName: "Crushed Iron Ore",
                    BaseProps: new MaterialProps(
                        Density: 5100.0, StructuralStrength: 0.25, Durability: 0.35, Flexibility: 0.08,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.2, Stability: 34.0, InherentEssence: 12.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "02_Crushed_Iron_Ore"),

                new MaterialDef(
                    Id: new DefinitionId("mat_iron_ore_powder"),
                    DisplayName: "Iron Ore Powder",
                    BaseProps: new MaterialProps(
                        Density: 5000.0, StructuralStrength: 0.2, Durability: 0.3, Flexibility: 0.05,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.2, Stability: 33.0, InherentEssence: 12.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "03_Iron_Ore_Powder"),

                new MaterialDef(
                    Id: new DefinitionId("mat_iron_ingot"),
                    DisplayName: "Iron Ingot",
                    BaseProps: new MaterialProps(
                        Density: 7800.0, StructuralStrength: 0.75, Durability: 0.85, Flexibility: 0.35,
                        MagicalAffinity: 0.2, MagicalConductivity: 0.4, Stability: 62.0, InherentEssence: 4.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Iron")),

                new MaterialDef(
                    Id: new DefinitionId("mat_refined_iron_ingot"),
                    DisplayName: "Refined Iron Ingot",
                    BaseProps: new MaterialProps(
                        Density: 7850.0, StructuralStrength: 0.82, Durability: 0.9, Flexibility: 0.38,
                        MagicalAffinity: 0.22, MagicalConductivity: 0.42, Stability: 68.0, InherentEssence: 3.5),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "06_Refined_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Iron")),

                new MaterialDef(
                    Id: new DefinitionId("mat_slag"),
                    DisplayName: "Slag",
                    BaseProps: new MaterialProps(
                        Density: 3000.0, StructuralStrength: 0.3, Durability: 0.2, Flexibility: 0.0,
                        MagicalAffinity: 0.0, MagicalConductivity: 0.0, Stability: 50.0, InherentEssence: 0.5),
                    Category: MaterialCategory.Waste,
                    IconPath: "04_Iron_Slag"),

                new MaterialDef(
                    Id: new DefinitionId("mat_molten_iron"),
                    DisplayName: "Molten Iron",
                    BaseProps: new MaterialProps(
                        Density: 7000.0, StructuralStrength: 0.8, Durability: 0.5, Flexibility: 0.9,
                        MagicalAffinity: 0.15, MagicalConductivity: 0.5, Stability: 40.0, InherentEssence: 6.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "14_Molten_Iron"),

                new MaterialDef(
                    Id: new DefinitionId("mat_pure_iron"),
                    DisplayName: "Pure Iron",
                    BaseProps: new MaterialProps(
                        Density: 7900.0, StructuralStrength: 0.9, Durability: 0.95, Flexibility: 0.4,
                        MagicalAffinity: 0.15, MagicalConductivity: 0.45, Stability: 75.0, InherentEssence: 3.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "06_Refined_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Iron")),

                new MaterialDef(
                    Id: new DefinitionId("mat_iron_impurities"),
                    DisplayName: "Iron Impurities",
                    BaseProps: new MaterialProps(
                        Density: 4500.0, StructuralStrength: 0.2, Durability: 0.15, Flexibility: 0.05,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.1, Stability: 30.0, InherentEssence: 0.2),
                    Category: MaterialCategory.Waste,
                    IconPath: "IronImpurities"),

                // ── World-Block Materials (mineable rock, ore deposits, soft ground) ──

                // Common Rock
                new MaterialDef(
                    Id: new DefinitionId("mat_granite"),
                    DisplayName: "Granite",
                    BaseProps: new MaterialProps(
                        Density: 2700.0, StructuralStrength: 0.8, Durability: 0.85, Flexibility: 0.05,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 70.0, InherentEssence: 2.0),
                    MapColor: 0xFF828282),

                new MaterialDef(
                    Id: new DefinitionId("mat_sandstone"),
                    DisplayName: "Sandstone",
                    BaseProps: new MaterialProps(
                        Density: 2300.0, StructuralStrength: 0.4, Durability: 0.45, Flexibility: 0.1,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 45.0, InherentEssence: 1.5),
                    MapColor: 0xFFC2A46C),

                new MaterialDef(
                    Id: new DefinitionId("mat_limestone"),
                    DisplayName: "Limestone",
                    BaseProps: new MaterialProps(
                        Density: 2500.0, StructuralStrength: 0.5, Durability: 0.5, Flexibility: 0.08,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.08, Stability: 50.0, InherentEssence: 3.0),
                    MapColor: 0xFFD2C8AA),

                new MaterialDef(
                    Id: new DefinitionId("mat_obsidian_ore"),
                    DisplayName: "Obsidian Ore",
                    BaseProps: new MaterialProps(
                        Density: 2400.0, StructuralStrength: 0.55, Durability: 0.65, Flexibility: 0.02,
                        MagicalAffinity: 0.35, MagicalConductivity: 0.3, Stability: 50.0, InherentEssence: 15.0),
                    MapColor: 0xFF321446,
                    MiningPurityRange: new MiningStatRange(Min: 0.20, Max: 0.70),
                    MiningYieldRange:  new MiningStatRange(Min: 0.25, Max: 0.75),
                    WorldRarity: 4.0f),

                new MaterialDef(
                    Id: new DefinitionId("mat_obsidian"),
                    DisplayName: "Obsidian",
                    BaseProps: new MaterialProps(
                        Density: 2400.0, StructuralStrength: 0.6, Durability: 0.7, Flexibility: 0.02,
                        MagicalAffinity: 0.4, MagicalConductivity: 0.35, Stability: 55.0, InherentEssence: 15.0),
                    Category: MaterialCategory.Exotic,
                    IconPath: "Crystal"),

                new MaterialDef(
                    Id: new DefinitionId("mat_basalt"),
                    DisplayName: "Basalt",
                    BaseProps: new MaterialProps(
                        Density: 3000.0, StructuralStrength: 0.7, Durability: 0.75, Flexibility: 0.05,
                        MagicalAffinity: 0.08, MagicalConductivity: 0.06, Stability: 65.0, InherentEssence: 2.5),
                    MapColor: 0xFF37373C),

                // Ore Deposits
                new MaterialDef(
                    Id: new DefinitionId("mat_coal"),
                    DisplayName: "Coal",
                    BaseProps: new MaterialProps(
                        Density: 1300.0, StructuralStrength: 0.2, Durability: 0.25, Flexibility: 0.05,
                        MagicalAffinity: 0.02, MagicalConductivity: 0.01, Stability: 25.0, InherentEssence: 1.0),
                    MapColor: 0xFF231E1E,
                    MiningPurityRange: new MiningStatRange(Min: 0.40, Max: 0.70), // Carbon purity is fairly consistent
                    MiningYieldRange:  new MiningStatRange(Min: 0.40, Max: 0.90),
                    WorldRarity: 1.0f),

                new MaterialDef(
                    Id: new DefinitionId("mat_copper_ore"),
                    DisplayName: "Copper Ore",
                    BaseProps: new MaterialProps(
                        Density: 4200.0, StructuralStrength: 0.35, Durability: 0.4, Flexibility: 0.15,
                        MagicalAffinity: 0.15, MagicalConductivity: 0.25, Stability: 38.0, InherentEssence: 8.0),
                    MapColor: 0xFF468C78,
                    MiningPurityRange: new MiningStatRange(Min: 0.20, Max: 0.65), // Often mixed with other minerals
                    MiningYieldRange:  new MiningStatRange(Min: 0.25, Max: 0.75),
                    WorldRarity: 2.0f),

                new MaterialDef(
                    Id: new DefinitionId("mat_gold_ore"),
                    DisplayName: "Gold Ore",
                    BaseProps: new MaterialProps(
                        Density: 5800.0, StructuralStrength: 0.25, Durability: 0.3, Flexibility: 0.2,
                        MagicalAffinity: 0.3, MagicalConductivity: 0.4, Stability: 42.0, InherentEssence: 20.0),
                    MapColor: 0xFFC8B43C,
                    MiningPurityRange: new MiningStatRange(Min: 0.15, Max: 0.70), // Highly variable — poor to exceptional seams
                    MiningYieldRange:  new MiningStatRange(Min: 0.05, Max: 0.35),
                    WorldRarity: 5.0f),

                // Soft Ground Materials
                new MaterialDef(
                    Id: new DefinitionId("mat_dirt"),
                    DisplayName: "Dirt",
                    BaseProps: new MaterialProps(
                        Density: 1500.0, StructuralStrength: 0.1, Durability: 0.1, Flexibility: 0.15,
                        MagicalAffinity: 0.02, MagicalConductivity: 0.02, Stability: 15.0, InherentEssence: 0.5),
                    MapColor: 0xFF785532),

                new MaterialDef(
                    Id: new DefinitionId("mat_clay"),
                    DisplayName: "Clay",
                    BaseProps: new MaterialProps(
                        Density: 1800.0, StructuralStrength: 0.15, Durability: 0.2, Flexibility: 0.3,
                        MagicalAffinity: 0.08, MagicalConductivity: 0.05, Stability: 22.0, InherentEssence: 1.0),
                    MapColor: 0xFFAA6E46),

                new MaterialDef(
                    Id: new DefinitionId("mat_gravel"),
                    DisplayName: "Gravel",
                    BaseProps: new MaterialProps(
                        Density: 1800.0, StructuralStrength: 0.12, Durability: 0.15, Flexibility: 0.02,
                        MagicalAffinity: 0.03, MagicalConductivity: 0.02, Stability: 18.0, InherentEssence: 0.3),
                    MapColor: 0xFF96918C),

                // Copper processing outputs
                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_copper_ore"),
                    DisplayName: "Crushed Copper Ore",
                    BaseProps: new MaterialProps(
                        Density: 4100.0, StructuralStrength: 0.3, Durability: 0.35, Flexibility: 0.12,
                        MagicalAffinity: 0.15, MagicalConductivity: 0.25, Stability: 37.0, InherentEssence: 8.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "02_Crushed_Iron_Ore"),

                new MaterialDef(
                    Id: new DefinitionId("mat_molten_copper"),
                    DisplayName: "Molten Copper",
                    BaseProps: new MaterialProps(
                        Density: 8000.0, StructuralStrength: 0.4, Durability: 0.3, Flexibility: 0.95,
                        MagicalAffinity: 0.18, MagicalConductivity: 0.6, Stability: 38.0, InherentEssence: 6.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "14_Molten_Iron"),

                new MaterialDef(
                    Id: new DefinitionId("mat_copper_ingot"),
                    DisplayName: "Copper Ingot",
                    BaseProps: new MaterialProps(
                        Density: 8900.0, StructuralStrength: 0.5, Durability: 0.6, Flexibility: 0.5,
                        MagicalAffinity: 0.2, MagicalConductivity: 0.7, Stability: 55.0, InherentEssence: 5.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Copper")),

                // Gameplay shorthand id (e.g. weapons/monsters); same stats/swatches as ingot.
                new MaterialDef(
                    Id: new DefinitionId("mat_copper"),
                    DisplayName: "Copper",
                    BaseProps: new MaterialProps(
                        Density: 8900.0, StructuralStrength: 0.5, Durability: 0.6, Flexibility: 0.5,
                        MagicalAffinity: 0.2, MagicalConductivity: 0.7, Stability: 55.0, InherentEssence: 5.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Copper")),

                // Gold processing outputs
                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_gold_ore"),
                    DisplayName: "Crushed Gold Ore",
                    BaseProps: new MaterialProps(
                        Density: 5800.0, StructuralStrength: 0.2, Durability: 0.25, Flexibility: 0.18,
                        MagicalAffinity: 0.3, MagicalConductivity: 0.4, Stability: 40.0, InherentEssence: 20.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "02_Crushed_Iron_Ore"),

                new MaterialDef(
                    Id: new DefinitionId("mat_molten_gold"),
                    DisplayName: "Molten Gold",
                    BaseProps: new MaterialProps(
                        Density: 17300.0, StructuralStrength: 0.3, Durability: 0.2, Flexibility: 0.98,
                        MagicalAffinity: 0.35, MagicalConductivity: 0.5, Stability: 40.0, InherentEssence: 18.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "14_Molten_Iron"),

                new MaterialDef(
                    Id: new DefinitionId("mat_gold_ingot"),
                    DisplayName: "Gold Ingot",
                    BaseProps: new MaterialProps(
                        Density: 19300.0, StructuralStrength: 0.25, Durability: 0.3, Flexibility: 0.6,
                        MagicalAffinity: 0.4, MagicalConductivity: 0.55, Stability: 60.0, InherentEssence: 22.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatchGold()),

                // Coal processing output
                new MaterialDef(
                    Id: new DefinitionId("mat_coke"),
                    DisplayName: "Coke",
                    BaseProps: new MaterialProps(
                        Density: 1100.0, StructuralStrength: 0.25, Durability: 0.3, Flexibility: 0.03,
                        MagicalAffinity: 0.03, MagicalConductivity: 0.02, Stability: 30.0, InherentEssence: 0.5),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "IronImpurities"),

                // Ogre bone processing output
                new MaterialDef(
                    Id: new DefinitionId("mat_ground_bone"),
                    DisplayName: "Ground Bone",
                    BaseProps: new MaterialProps(
                        Density: 1500.0, StructuralStrength: 0.35, Durability: 0.4, Flexibility: 0.1,
                        MagicalAffinity: 0.45, MagicalConductivity: 0.35, Stability: 48.0, InherentEssence: 24.0),
                    Category: MaterialCategory.Intermediate,
                    IconPath: "OgreBone",
                    StructuralSwatchSprites: StructuralSwatch("Bone")),

                // ── New Alloy / Metal Materials ────────────────────────────────────
                new MaterialDef(
                    Id: new DefinitionId("mat_bronze"),
                    DisplayName: "Bronze",
                    BaseProps: new MaterialProps(
                        Density: 8700.0, StructuralStrength: 0.65, Durability: 0.7, Flexibility: 0.3,
                        MagicalAffinity: 0.15, MagicalConductivity: 0.35, Stability: 58.0, InherentEssence: 4.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Bronze")),

                new MaterialDef(
                    Id: new DefinitionId("mat_silver"),
                    DisplayName: "Silver",
                    BaseProps: new MaterialProps(
                        Density: 10500.0, StructuralStrength: 0.45, Durability: 0.5, Flexibility: 0.55,
                        MagicalAffinity: 0.6, MagicalConductivity: 0.8, Stability: 52.0, InherentEssence: 15.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Silver")),

                new MaterialDef(
                    Id: new DefinitionId("mat_platinum"),
                    DisplayName: "Platinum",
                    BaseProps: new MaterialProps(
                        Density: 21450.0, StructuralStrength: 0.55, Durability: 0.65, Flexibility: 0.45,
                        MagicalAffinity: 0.5, MagicalConductivity: 0.6, Stability: 72.0, InherentEssence: 30.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Platinum")),

                new MaterialDef(
                    Id: new DefinitionId("mat_orichalcum"),
                    DisplayName: "Orichalcum",
                    BaseProps: new MaterialProps(
                        Density: 6500.0, StructuralStrength: 0.95, Durability: 0.95, Flexibility: 0.5,
                        MagicalAffinity: 0.85, MagicalConductivity: 0.85, Stability: 85.0, InherentEssence: 40.0),
                    Category: MaterialCategory.Exotic,
                    IconPath: "Mithril",
                    StructuralSwatchSprites: StructuralSwatch("Orichalcum")),

                new MaterialDef(
                    Id: new DefinitionId("mat_blacksteel"),
                    DisplayName: "Blacksteel",
                    BaseProps: new MaterialProps(
                        Density: 8200.0, StructuralStrength: 0.92, Durability: 0.93, Flexibility: 0.3,
                        MagicalAffinity: 0.3, MagicalConductivity: 0.25, Stability: 78.0, InherentEssence: 8.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "07_Steel_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Blacksteel")),

                new MaterialDef(
                    Id: new DefinitionId("mat_tin"),
                    DisplayName: "Tin",
                    BaseProps: new MaterialProps(
                        Density: 7300.0, StructuralStrength: 0.35, Durability: 0.4, Flexibility: 0.5,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.2, Stability: 40.0, InherentEssence: 3.0),
                    Category: MaterialCategory.RefinedMetal,
                    IconPath: "05_Iron_Ingot",
                    StructuralSwatchSprites: StructuralSwatch("Tin")),

                // ── New Wood Materials ────────────────────────────────────────────────
                new MaterialDef(
                    Id: new DefinitionId("mat_wood_yew"),
                    DisplayName: "Yew Wood",
                    BaseProps: new MaterialProps(
                        Density: 670.0, StructuralStrength: 0.55, Durability: 0.6, Flexibility: 0.75,
                        MagicalAffinity: 0.35, MagicalConductivity: 0.25, Stability: 48.0, InherentEssence: 12.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "Oakwood",
                    StructuralSwatchSprites: StructuralSwatch("Yew")),

                new MaterialDef(
                    Id: new DefinitionId("mat_wood_ebony"),
                    DisplayName: "Ebony Wood",
                    BaseProps: new MaterialProps(
                        Density: 1100.0, StructuralStrength: 0.7, Durability: 0.75, Flexibility: 0.3,
                        MagicalAffinity: 0.5, MagicalConductivity: 0.4, Stability: 60.0, InherentEssence: 18.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "Oakwood",
                    StructuralSwatchSprites: StructuralSwatch("Ebony")),

                // Crushed Rock Materials (outputs from mechanical crushing)
                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_granite"),
                    DisplayName: "Crushed Granite",
                    BaseProps: new MaterialProps(
                        Density: 2600.0, StructuralStrength: 0.7, Durability: 0.75, Flexibility: 0.04,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 68.0, InherentEssence: 2.0),
                    IconPath: "03_Iron_Ore_Powder"),

                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_sandstone"),
                    DisplayName: "Crushed Sandstone",
                    BaseProps: new MaterialProps(
                        Density: 2200.0, StructuralStrength: 0.35, Durability: 0.4, Flexibility: 0.08,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 43.0, InherentEssence: 1.5),
                    IconPath: "03_Iron_Ore_Powder"),

                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_limestone"),
                    DisplayName: "Crushed Limestone",
                    BaseProps: new MaterialProps(
                        Density: 2400.0, StructuralStrength: 0.45, Durability: 0.45, Flexibility: 0.06,
                        MagicalAffinity: 0.1, MagicalConductivity: 0.08, Stability: 48.0, InherentEssence: 3.0),
                    IconPath: "03_Iron_Ore_Powder"),

                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_basalt"),
                    DisplayName: "Crushed Basalt",
                    BaseProps: new MaterialProps(
                        Density: 2900.0, StructuralStrength: 0.6, Durability: 0.65, Flexibility: 0.04,
                        MagicalAffinity: 0.08, MagicalConductivity: 0.06, Stability: 63.0, InherentEssence: 2.5),
                    IconPath: "03_Iron_Ore_Powder"),

                new MaterialDef(
                    Id: new DefinitionId("mat_crushed_obsidian_ore"),
                    DisplayName: "Crushed Obsidian Ore",
                    BaseProps: new MaterialProps(
                        Density: 2300.0, StructuralStrength: 0.5, Durability: 0.6, Flexibility: 0.02,
                        MagicalAffinity: 0.35, MagicalConductivity: 0.3, Stability: 48.0, InherentEssence: 15.0),
                    IconPath: "03_Iron_Ore_Powder"),

                // ── Biological Materials (character body, corpse drops) ──────────────

                new MaterialDef(
                    Id: new DefinitionId("mat_cloth"),
                    DisplayName: "Cloth",
                    BaseProps: new MaterialProps(
                        Density: 300.0, StructuralStrength: 0.05, Durability: 0.3, Flexibility: 0.95,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 20.0, InherentEssence: 1.0),
                    Category: MaterialCategory.Organic,
                    IconPath: "Leather",
                    CategoryGroup: MaterialCategoryGroup.LightLayer,
                    SlotsConsumed: 1,
                    LayerOrder: 1,
                    StructuralSwatchSprites: StructuralSwatch("Cloth")),

                new MaterialDef(
                    Id: new DefinitionId("mat_flesh"),
                    DisplayName: "Flesh",
                    BaseProps: new MaterialProps(
                        Density: 1050.0, StructuralStrength: 0.1, Durability: 0.3, Flexibility: 0.8,
                        MagicalAffinity: 0.05, MagicalConductivity: 0.05, Stability: 20.0, InherentEssence: 2.0),
                    Category: MaterialCategory.Organic),

                new MaterialDef(
                    Id: new DefinitionId("mat_meat"),
                    DisplayName: "Meat",
                    BaseProps: new MaterialProps(
                        Density: 800.0, StructuralStrength: 0.05, Durability: 0.1, Flexibility: 0.9,
                        MagicalAffinity: 0.02, MagicalConductivity: 0.02, Stability: 10.0, InherentEssence: 1.0),
                    Category: MaterialCategory.Organic)
            ];
        }

        private static List<ProcessingRecipeDef> SeedRecipes()
        {
            return
            [
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_iron_ore"),
                    DisplayName: "Crush Iron Ore",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_iron_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_ore_powder"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 100.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_smelt_iron_ore"),
                    DisplayName: "Smelt Iron Ore",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_iron_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_iron"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0),  // Yield drives primary/waste split dynamically
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,  // Waste fraction = (1 - yield)
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 600.0, H_opt: 800.0, H_max: 1200.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_smelt_iron_ore_powder"),
                    DisplayName: "Smelt Iron Ore Powder",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_iron_ore_powder"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_iron"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0),  // Yield drives primary/waste split dynamically
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,  // Waste fraction = (1 - yield)
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 600.0, H_opt: 800.0, H_max: 1200.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_cast_iron_ingot"),
                    DisplayName: "Cast Iron Ingot",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_molten_iron"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 1,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.05,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 200.0, H_opt: 400.0, H_max: 700.0)),

                new ProcessingRecipeDef(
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
                    HeatWindow: new HeatWindowDef(H_min: 600.0, H_opt: 900.0, H_max: 1100.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_purify_molten_iron"),
                    DisplayName: "Purify Molten Iron",
                    ProcessType: ProcessType.Purification,
                    InputMaterialId: new DefinitionId("mat_molten_iron"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 1,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_iron"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 0.9,
                        AddTags: ProcessingTag.Purified),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 0.1,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 1000.0, H_opt: 1200.0, H_max: 1400.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_purify_mithril"),
                    DisplayName: "Purify Mithril",
                    ProcessType: ProcessType.Purification,
                    InputMaterialId: new DefinitionId("mat_mithril"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 1,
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
                    HeatWindow: new HeatWindowDef(H_min: 1000.0, H_opt: 1400.0, H_max: 1800.0)),

                new ProcessingRecipeDef(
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
                    StabilityIncrease: 25.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crystal_essence"),
                    DisplayName: "Extract Crystal Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crystal"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crystal_drained"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.8),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_forge_starsteel"),
                    DisplayName: "Forge Starsteel (Advanced Magic)",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_mithril"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 2,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_starsteel_forged"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.95),
                    HeatWindow: new HeatWindowDef(H_min: 2000.0, H_opt: 2500.0, H_max: 3000.0),
                    RecipeMagicOverrides: new MagicAugmentationParams(
                        DiminishingReturnsExponent: 0.6,
                        VarianceMultiplier: 0.2,
                        DestabilisationRiskMultiplier: 0.15,
                        CatastrophicRiskMultiplier: 0.02,
                        CatastrophicRiskExponent: 2.5,
                        MaxModifiersAffectedBase: 3.0)),

                // ── Refined Iron Ingot → Pure Iron ──────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_purify_refined_iron_ingot"),
                    DisplayName: "Purify Refined Iron Ingot",
                    ProcessType: ProcessType.Purification,
                    InputMaterialId: new DefinitionId("mat_refined_iron_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 2,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_pure_iron"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.92,
                        AddTags: ProcessingTag.Purified),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_impurities"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 0.08,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 800.0, H_opt: 1100.0, H_max: 1350.0)),

                // ── Copper Ore chain ────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_copper_ore"),
                    DisplayName: "Crush Copper Ore",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_copper_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_copper_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 80.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_smelt_copper_ore"),
                    DisplayName: "Smelt Copper Ore",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_crushed_copper_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_copper"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 500.0, H_opt: 700.0, H_max: 1100.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_cast_copper_ingot"),
                    DisplayName: "Cast Copper Ingot",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_molten_copper"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 1,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_copper_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.05,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 100.0, H_opt: 300.0, H_max: 600.0)),

                // ── Gold Ore chain ───────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_gold_ore"),
                    DisplayName: "Crush Gold Ore",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_gold_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_gold_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 90.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_smelt_gold_ore"),
                    DisplayName: "Smelt Gold Ore",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_crushed_gold_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_gold"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 700.0, H_opt: 900.0, H_max: 1300.0)),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_cast_gold_ingot"),
                    DisplayName: "Cast Gold Ingot",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_molten_gold"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 1,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_gold_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.03,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 50.0, H_opt: 200.0, H_max: 500.0)),

                // ── Coal → Coke ──────────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_process_coal"),
                    DisplayName: "Coke Coal",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_coal"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_coke"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.75),
                    HeatWindow: new HeatWindowDef(H_min: 600.0, H_opt: 900.0, H_max: 1200.0)),

                // ── Ogre Bone → Ground Bone ──────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_grind_ogre_bone"),
                    DisplayName: "Grind Ogre Bone",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_ogre_bone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_ground_bone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 60.0),

                // ── Rock Crushing Recipes ─────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_granite"),
                    DisplayName: "Crush Granite",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_granite"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_granite"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 120.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_sandstone"),
                    DisplayName: "Crush Sandstone",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_sandstone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_sandstone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 60.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_limestone"),
                    DisplayName: "Crush Limestone",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_limestone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_limestone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 70.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_basalt"),
                    DisplayName: "Crush Basalt",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_basalt"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_basalt"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 110.0),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_crush_obsidian_ore"),
                    DisplayName: "Crush Obsidian Ore",
                    ProcessType: ProcessType.Mechanical,
                    InputMaterialId: new DefinitionId("mat_obsidian_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_obsidian_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0),
                    MechanicalForceThreshold: 130.0),

                // ══════════════════════════════════════════════════════════════════════
                // ══  Extraction Recipes (extract essence from materials)  ═════════════
                // ══════════════════════════════════════════════════════════════════════

                // ── Raw Materials ────────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_iron_ore"),
                    DisplayName: "Extract Iron Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_iron_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_ore"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_ogre_bone"),
                    DisplayName: "Extract Ogre Bone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_ogre_bone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_ogre_bone"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_sand"),
                    DisplayName: "Extract Sand Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_sand"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_sand"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                // ── Metals ───────────────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_iron"),
                    DisplayName: "Extract Iron Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_iron"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.4),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_steel"),
                    DisplayName: "Extract Steel Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_steel"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_steel"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.35),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_mithril"),
                    DisplayName: "Extract Mithril Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_mithril"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_mithril"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.7),

                // ── Organic ──────────────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_wood_oak"),
                    DisplayName: "Extract Oak Wood Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_wood_oak"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_wood_oak"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_wood_ash"),
                    DisplayName: "Extract Ash Wood Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_wood_ash"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_wood_ash"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.55),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_leather"),
                    DisplayName: "Extract Leather Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_leather"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_leather"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                // ── Exotic ───────────────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_dragonbone"),
                    DisplayName: "Extract Dragon Bone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_dragonbone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_dragonbone"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.75),

                // NOTE: Crystal extraction recipe already exists above (recipe_extract_crystal_essence)

                // ── Processed Materials ──────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_iron_ore"),
                    DisplayName: "Extract Crushed Iron Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_iron_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_iron_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_iron_ore_powder"),
                    DisplayName: "Extract Iron Ore Powder Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_iron_ore_powder"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_ore_powder"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_iron_ingot"),
                    DisplayName: "Extract Iron Ingot Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_iron_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_iron_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.4),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_refined_iron_ingot"),
                    DisplayName: "Extract Refined Iron Ingot Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_refined_iron_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_refined_iron_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.35),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_slag"),
                    DisplayName: "Extract Slag Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_slag"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ExtractionEfficiency: 0.2),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_molten_iron"),
                    DisplayName: "Extract Molten Iron Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_molten_iron"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_iron"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.45),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_pure_iron"),
                    DisplayName: "Extract Pure Iron Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_pure_iron"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_pure_iron"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                // ── World-Block Materials ────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_granite"),
                    DisplayName: "Extract Granite Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_granite"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_granite"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.25),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_sandstone"),
                    DisplayName: "Extract Sandstone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_sandstone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_sandstone"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.2),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_limestone"),
                    DisplayName: "Extract Limestone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_limestone"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_limestone"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_obsidian_ore"),
                    DisplayName: "Extract Obsidian Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_obsidian_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_obsidian_ore"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_obsidian"),
                    DisplayName: "Extract Obsidian Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_obsidian"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_obsidian"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.65),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_basalt"),
                    DisplayName: "Extract Basalt Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_basalt"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_basalt"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.25),

                // ── Crushed Rock Extraction Recipes ──────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_granite"),
                    DisplayName: "Extract Crushed Granite Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_granite"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_granite"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.25),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_sandstone"),
                    DisplayName: "Extract Crushed Sandstone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_sandstone"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_sandstone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.2),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_limestone"),
                    DisplayName: "Extract Crushed Limestone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_limestone"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_limestone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_basalt"),
                    DisplayName: "Extract Crushed Basalt Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_basalt"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_basalt"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.25),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_obsidian_ore"),
                    DisplayName: "Extract Crushed Obsidian Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_obsidian_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_obsidian_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_coal"),
                    DisplayName: "Extract Coal Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_coal"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_coal"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.2),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_copper_ore"),
                    DisplayName: "Extract Copper Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_copper_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_copper_ore"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_gold_ore"),
                    DisplayName: "Extract Gold Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_gold_ore"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_gold_ore"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                // ── Soft Ground Materials ────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_dirt"),
                    DisplayName: "Extract Dirt Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_dirt"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ExtractionEfficiency: 0.15),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_clay"),
                    DisplayName: "Extract Clay Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_clay"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_clay"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.2),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_gravel"),
                    DisplayName: "Extract Gravel Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_gravel"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ExtractionEfficiency: 0.1),

                // ── Copper Processing Outputs ────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_copper_ore"),
                    DisplayName: "Extract Crushed Copper Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_copper_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_copper_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.5),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_molten_copper"),
                    DisplayName: "Extract Molten Copper Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_molten_copper"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_copper"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.45),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_copper_ingot"),
                    DisplayName: "Extract Copper Ingot Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_copper_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_copper_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.4),

                // ── Gold Processing Outputs ──────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_crushed_gold_ore"),
                    DisplayName: "Extract Crushed Gold Ore Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_crushed_gold_ore"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_crushed_gold_ore"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_molten_gold"),
                    DisplayName: "Extract Molten Gold Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_molten_gold"),
                    RequiredInputState: MaterialState.Liquid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_molten_gold"),
                        OutputState: MaterialState.Liquid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.55),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_gold_ingot"),
                    DisplayName: "Extract Gold Ingot Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_gold_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_gold_ingot"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.55),

                // ── Coal & Bone Processing Outputs ───────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_coke"),
                    DisplayName: "Extract Coke Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_coke"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ExtractionEfficiency: 0.15),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_ground_bone"),
                    DisplayName: "Extract Ground Bone Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_ground_bone"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_ground_bone"),
                        OutputState: MaterialState.Granular,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                // ── Iron Impurities ──────────────────────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_iron_impurities"),
                    DisplayName: "Extract Iron Impurities Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_iron_impurities"),
                    RequiredInputState: MaterialState.Granular,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ExtractionEfficiency: 0.1),

                // ── New Material Extraction Recipes ──────────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_bronze"),
                    DisplayName: "Extract Bronze Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_bronze"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_bronze"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.35),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_silver"),
                    DisplayName: "Extract Silver Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_silver"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_silver"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.55),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_platinum"),
                    DisplayName: "Extract Platinum Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_platinum"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_platinum"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_orichalcum"),
                    DisplayName: "Extract Orichalcum Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_orichalcum"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_orichalcum"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.7),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_blacksteel"),
                    DisplayName: "Extract Blacksteel Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_blacksteel"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_blacksteel"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.4),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_tin"),
                    DisplayName: "Extract Tin Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_tin"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_tin"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.3),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_wood_yew"),
                    DisplayName: "Extract Yew Wood Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_wood_yew"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_wood_yew"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.55),

                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_extract_wood_ebony"),
                    DisplayName: "Extract Ebony Wood Essence",
                    ProcessType: ProcessType.Extraction,
                    InputMaterialId: new DefinitionId("mat_wood_ebony"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 0,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_essence_energy"),
                        OutputState: MaterialState.Energy,
                        QuantityMultiplier: 1.0),
                    ByproductOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_wood_ebony"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 1.0,
                        AddTags: ProcessingTag.Drained),
                    ExtractionEfficiency: 0.6),

                // ── Alloy Recipe: Bronze (Copper + Tin) ─────────────────────────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_alloy_bronze"),
                    DisplayName: "Alloy Bronze",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_copper_ingot"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 1,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_bronze"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.9),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.1,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 700.0, H_opt: 950.0, H_max: 1200.0)),

                // ── Alloy Recipe: Blacksteel (Steel + Coal/Coke at high temp) ────────
                new ProcessingRecipeDef(
                    Id: new DefinitionId("recipe_forge_blacksteel"),
                    DisplayName: "Forge Blacksteel",
                    ProcessType: ProcessType.Thermal,
                    InputMaterialId: new DefinitionId("mat_steel"),
                    RequiredInputState: MaterialState.Solid,
                    MinProcessedTier: 2,
                    PrimaryOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_blacksteel"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.85),
                    WasteOutput: new ProcessingOutputDef(
                        MaterialId: new DefinitionId("mat_slag"),
                        OutputState: MaterialState.Solid,
                        QuantityMultiplier: 0.15,
                        AddTags: ProcessingTag.Waste,
                        IsWasteOutput: true),
                    HeatWindow: new HeatWindowDef(H_min: 1400.0, H_opt: 1800.0, H_max: 2200.0))
            ];
        }

        private static List<ProcessingStationDef> SeedStations()
        {
            return
            [
                new ProcessingStationDef(
                    Id: new DefinitionId("station_basic_forge"),
                    DisplayName: "Basic Forge",
                    SupportedProcessTypes: [ProcessType.Thermal, ProcessType.Purification],
                    MagicParams: MagicAugmentationParams.Default,
                    BaseEfficiencyMultiplier: 1.0,
                    MaxHeatCapacity: 1500.0),

                new ProcessingStationDef(
                    Id: new DefinitionId("station_arcane_forge"),
                    DisplayName: "Arcane Forge",
                    SupportedProcessTypes: [ProcessType.Thermal, ProcessType.Purification, ProcessType.Stabilisation],
                    MagicParams: new MagicAugmentationParams(
                        DiminishingReturnsExponent: 0.55,
                        VarianceMultiplier: 0.1,
                        DestabilisationRiskMultiplier: 0.08,
                        CatastrophicRiskMultiplier: 0.008,
                        MaxModifiersAffectedBase: 2.5),
                    BaseEfficiencyMultiplier: 1.2,
                    MaxHeatCapacity: 3000.0),

                new ProcessingStationDef(
                    Id: new DefinitionId("station_essence_extractor"),
                    DisplayName: "Essence Extractor",
                    SupportedProcessTypes: [ProcessType.Extraction],
                    MagicParams: MagicAugmentationParams.Default,
                    BaseEfficiencyMultiplier: 1.5,
                    MaxHeatCapacity: 0.0),

                new ProcessingStationDef(
                    Id: new DefinitionId("station_mechanical_press"),
                    DisplayName: "Mechanical Press",
                    SupportedProcessTypes: [ProcessType.Mechanical],
                    MagicParams: new MagicAugmentationParams(
                        DiminishingReturnsExponent: 0.4,
                        DestabilisationRiskMultiplier: 0.05),
                    BaseEfficiencyMultiplier: 1.0,
                    MaxHeatCapacity: 0.0)
            ];
        }
    }
}
