using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Stub service for material definitions until real data is available.
    /// Provides sample materials for testing the crafting UI.
    /// </summary>
    public sealed class StubMaterialDefinitionService
    {
        private readonly List<MaterialDef> _materials = new();

        public StubMaterialDefinitionService()
        {
            InitializeSampleMaterials();
        }

        public IReadOnlyList<MaterialDef> GetAllMaterials() => _materials;

        public MaterialDef? GetMaterialById(DefinitionId id)
            => _materials.FirstOrDefault(m => m.Id == id);

        private static IReadOnlyList<SpriteRef> StubStructuralSwatch(string fileBaseName) =>
            new[] { new SpriteRef($"Images/Items/Parts/Structural/{fileBaseName}") };

        private static IReadOnlyList<SpriteRef> StubStructuralSwatchGold() =>
        [
            new SpriteRef("Images/Items/Parts/Structural/Gold1"),
            new SpriteRef("Images/Items/Parts/Structural/Gold2"),
            new SpriteRef("Images/Items/Parts/Structural/Gold3"),
            new SpriteRef("Images/Items/Parts/Structural/Gold4"),
        ];

        private void InitializeSampleMaterials()
        {
            // Body tissue materials (used by SpeciesBodyGenerator for body part mass calculations)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_flesh"),
                DisplayName: "Flesh",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 1050.0,
                    StructuralStrength: 0.05,
                    Durability: 0.1,
                    Flexibility: 0.8,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 10.0,
                    InherentEssence: 1.0),
                IconPath: "Leather"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_bone"),
                DisplayName: "Bone",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 1900.0,
                    StructuralStrength: 0.6,
                    Durability: 0.5,
                    Flexibility: 0.05,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.05,
                    Stability: 40.0,
                    InherentEssence: 2.0),
                IconPath: "OgreBone"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_cartilage"),
                DisplayName: "Cartilage",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 1100.0,
                    StructuralStrength: 0.15,
                    Durability: 0.2,
                    Flexibility: 0.6,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 15.0,
                    InherentEssence: 0.5),
                IconPath: "Leather"));

            // Raw Materials (for processing)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_ore"),
                DisplayName: "Iron Ore",
                Category: MaterialCategory.Raw,
                BaseProps: new MaterialProps(
                    Density: 5200.0,
                    StructuralStrength: 0.3,
                    Durability: 0.4,
                    Flexibility: 0.1,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.2,
                    Stability: 35.0,
                    InherentEssence: 12.0),
                IconPath: "01_Raw_Iron_Ore"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_ogre_bone"),
                DisplayName: "Ogre Bone",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 2200.0,
                    StructuralStrength: 0.6,
                    Durability: 0.7,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.3,
                    Stability: 55.0,
                    InherentEssence: 28.0),
                IconPath: "OgreBone",
                StructuralSwatchSprites: StubStructuralSwatch("Bone")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_sand"),
                DisplayName: "Sand",
                Category: MaterialCategory.Raw,
                BaseProps: new MaterialProps(
                    Density: 1600.0,
                    StructuralStrength: 0.1,
                    Durability: 0.1,
                    Flexibility: 0.0,
                    MagicalAffinity: 0.05,
                    MagicalConductivity: 0.05,
                    Stability: 20.0,
                    InherentEssence: 1.0),
                IconPath: "Sand"));

            // Metals
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron"),
                DisplayName: "Iron",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7800.0,
                    StructuralStrength: 0.7,
                    Durability: 0.8,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.4,
                    Stability: 60.0,
                    InherentEssence: 5.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Iron")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_copper"),
                DisplayName: "Copper",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 8900.0,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.7,
                    Stability: 55.0,
                    InherentEssence: 5.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Copper")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_steel"),
                DisplayName: "Steel",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7900.0,
                    StructuralStrength: 0.9,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.3,
                    Stability: 70.0,
                    InherentEssence: 3.0),
                IconPath: "07_Steel_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Steel")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_mithril"),
                DisplayName: "Mithril",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 3500.0,
                    StructuralStrength: 1.0,
                    Durability: 1.0,
                    Flexibility: 0.6,
                    MagicalAffinity: 0.8,
                    MagicalConductivity: 0.9,
                    Stability: 80.0,
                    InherentEssence: 25.0),
                IconPath: "Mithril",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Mithril")));

            // Organic
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_oak"),
                DisplayName: "Oak Wood",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 700.0,
                    StructuralStrength: 0.4,
                    Durability: 0.5,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.3,
                    MagicalConductivity: 0.2,
                    Stability: 40.0,
                    InherentEssence: 8.0),
                IconPath: "Oakwood",
                StructuralSwatchSprites: StubStructuralSwatch("OakWood")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_ash"),
                DisplayName: "Ash Wood",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 650.0,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.7,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.3,
                    Stability: 45.0,
                    InherentEssence: 10.0),
                IconPath: "AshWood",
                StructuralSwatchSprites: StubStructuralSwatch("AshWood")));

            // Cloth (wear-layer material — LightLayer, slot cost 1)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_cloth"),
                DisplayName: "Cloth",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 300.0,
                    StructuralStrength: 0.05,
                    Durability: 0.3,
                    Flexibility: 0.95,
                    MagicalAffinity: 0.05,
                    MagicalConductivity: 0.05,
                    Stability: 20.0,
                    InherentEssence: 1.0),
                IconPath: "Leather",
                CategoryGroup: MaterialCategoryGroup.LightLayer,
                SlotsConsumed: 1,
                LayerOrder: 1,
                StructuralSwatchSprites: StubStructuralSwatch("Cloth")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_leather"),
                DisplayName: "Leather",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 900.0,
                    StructuralStrength: 0.3,
                    Durability: 0.6,
                    Flexibility: 0.8,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.1,
                    Stability: 35.0,
                    InherentEssence: 2.0),
                IconPath: "Leather",
                CategoryGroup: MaterialCategoryGroup.MediumLayer,
                SlotsConsumed: 2,
                LayerOrder: 2,
                StructuralSwatchSprites: StubStructuralSwatch("Leather")));

            // Exotic
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_dragonbone"),
                DisplayName: "Dragon Bone",
                Category: MaterialCategory.Exotic,
                BaseProps: new MaterialProps(
                    Density: 2500.0,
                    StructuralStrength: 0.8,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.7,
                    MagicalConductivity: 0.6,
                    Stability: 75.0,
                    InherentEssence: 50.0),
                IconPath: "DragonBone",
                StructuralSwatchSprites: StubStructuralSwatch("Bone")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_crystal"),
                DisplayName: "Crystal",
                Category: MaterialCategory.Crystal,
                BaseProps: new MaterialProps(
                    Density: 2600.0,
                    StructuralStrength: 0.5,
                    Durability: 0.4,
                    Flexibility: 0.1,
                    MagicalAffinity: 1.0,
                    MagicalConductivity: 1.0,
                    Stability: 30.0,
                    InherentEssence: 100.0),
                IconPath: "Crystal"));

            // Processed Materials (outputs from crafting recipes)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_crushed_iron_ore"),
                DisplayName: "Crushed Iron Ore",
                Category: MaterialCategory.Intermediate,
                BaseProps: new MaterialProps(
                    Density: 5100.0,
                    StructuralStrength: 0.25,
                    Durability: 0.35,
                    Flexibility: 0.08,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.2,
                    Stability: 34.0,
                    InherentEssence: 12.0),
                IconPath: "02_Crushed_Iron_Ore"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_ore_powder"),
                DisplayName: "Iron Ore Powder",
                Category: MaterialCategory.Intermediate,
                BaseProps: new MaterialProps(
                    Density: 5000.0,
                    StructuralStrength: 0.2,
                    Durability: 0.3,
                    Flexibility: 0.05,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.2,
                    Stability: 33.0,
                    InherentEssence: 12.0),
                IconPath: "03_Iron_Ore_Powder"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_ingot"),
                DisplayName: "Iron Ingot",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7800.0,
                    StructuralStrength: 0.75,
                    Durability: 0.85,
                    Flexibility: 0.35,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.4,
                    Stability: 62.0,
                    InherentEssence: 4.0),
                IconPath: "05_Iron_Ingot",
                StructuralSwatchSprites: StubStructuralSwatch("Iron")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_refined_iron_ingot"),
                DisplayName: "Refined Iron Ingot",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7850.0,
                    StructuralStrength: 0.82,
                    Durability: 0.9,
                    Flexibility: 0.38,
                    MagicalAffinity: 0.22,
                    MagicalConductivity: 0.42,
                    Stability: 68.0,
                    InherentEssence: 3.5),
                IconPath: "06_Refined_Iron_Ingot",
                StructuralSwatchSprites: StubStructuralSwatch("Iron")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_slag"),
                DisplayName: "Slag",
                Category: MaterialCategory.Waste,
                BaseProps: new MaterialProps(
                    Density: 3000.0,
                    StructuralStrength: 0.3,
                    Durability: 0.2,
                    Flexibility: 0.0,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 50.0,
                    InherentEssence: 0.5),
                IconPath: "04_Iron_Slag"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_molten_iron"),
                DisplayName: "Molten Iron",
                Category: MaterialCategory.Intermediate,
                BaseProps: new MaterialProps(
                    Density: 7000.0,
                    StructuralStrength: 0.8,
                    Durability: 0.5,
                    Flexibility: 0.9,
                    MagicalAffinity: 0.15,
                    MagicalConductivity: 0.5,
                    Stability: 40.0,
                    InherentEssence: 6.0),
                IconPath: "14_Molten_Iron"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_pure_iron"),
                DisplayName: "Pure Iron",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7900.0,
                    StructuralStrength: 0.9,
                    Durability: 0.95,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.15,
                    MagicalConductivity: 0.45,
                    Stability: 75.0,
                    InherentEssence: 3.0),
                IconPath: "06_Refined_Iron_Ingot",
                StructuralSwatchSprites: StubStructuralSwatch("Iron")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_impurities"),
                DisplayName: "Iron Impurities",
                Category: MaterialCategory.Waste,
                BaseProps: new MaterialProps(
                    Density: 4500.0,
                    StructuralStrength: 0.2,
                    Durability: 0.15,
                    Flexibility: 0.05,
                    MagicalAffinity: 0.05,
                    MagicalConductivity: 0.1,
                    Stability: 30.0,
                    InherentEssence: 0.2),
                IconPath: "IronImpurities"));

            // Gold materials (seeded in starting inventory)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_gold_ore"),
                DisplayName: "Gold Ore",
                Category: MaterialCategory.Raw,
                BaseProps: new MaterialProps(
                    Density: 19300.0,
                    StructuralStrength: 0.2,
                    Durability: 0.3,
                    Flexibility: 0.15,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.5,
                    Stability: 30.0,
                    InherentEssence: 20.0),
                IconPath: "GoldOre"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_gold_ingot"),
                DisplayName: "Gold Ingot",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 19300.0,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.6,
                    MagicalAffinity: 0.6,
                    MagicalConductivity: 0.7,
                    Stability: 55.0,
                    InherentEssence: 18.0),
                IconPath: "GoldIngot",
                StructuralSwatchSprites: StubStructuralSwatchGold()));

            // Additional seeded materials
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_coke"),
                DisplayName: "Coke",
                Category: MaterialCategory.Intermediate,
                BaseProps: new MaterialProps(
                    Density: 1000.0,
                    StructuralStrength: 0.1,
                    Durability: 0.1,
                    Flexibility: 0.0,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 15.0,
                    InherentEssence: 0.5),
                IconPath: "Coke"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_crushed_granite"),
                DisplayName: "Crushed Granite",
                Category: MaterialCategory.Rock,
                BaseProps: new MaterialProps(
                    Density: 2700.0,
                    StructuralStrength: 0.3,
                    Durability: 0.4,
                    Flexibility: 0.0,
                    MagicalAffinity: 0.02,
                    MagicalConductivity: 0.02,
                    Stability: 40.0,
                    InherentEssence: 0.5),
                IconPath: "CrushedGranite"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_granite"),
                DisplayName: "Granite",
                Category: MaterialCategory.Rock,
                BaseProps: new MaterialProps(
                    Density: 2750.0,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.0,
                    MagicalAffinity: 0.02,
                    MagicalConductivity: 0.02,
                    Stability: 50.0,
                    InherentEssence: 1.0),
                IconPath: "Granite"));

            // New Metal Materials
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_bronze"),
                DisplayName: "Bronze",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 8700.0,
                    StructuralStrength: 0.65,
                    Durability: 0.7,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.15,
                    MagicalConductivity: 0.35,
                    Stability: 58.0,
                    InherentEssence: 4.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Bronze")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_silver"),
                DisplayName: "Silver",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 10500.0,
                    StructuralStrength: 0.45,
                    Durability: 0.5,
                    Flexibility: 0.55,
                    MagicalAffinity: 0.6,
                    MagicalConductivity: 0.8,
                    Stability: 52.0,
                    InherentEssence: 15.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Silver")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_platinum"),
                DisplayName: "Platinum",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 21450.0,
                    StructuralStrength: 0.55,
                    Durability: 0.65,
                    Flexibility: 0.45,
                    MagicalAffinity: 0.5,
                    MagicalConductivity: 0.6,
                    Stability: 72.0,
                    InherentEssence: 30.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Platinum")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_orichalcum"),
                DisplayName: "Orichalcum",
                Category: MaterialCategory.Exotic,
                BaseProps: new MaterialProps(
                    Density: 6500.0,
                    StructuralStrength: 0.95,
                    Durability: 0.95,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.85,
                    MagicalConductivity: 0.85,
                    Stability: 85.0,
                    InherentEssence: 40.0),
                IconPath: "Mithril",
                StructuralSwatchSprites: StubStructuralSwatch("Orichalcum")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_blacksteel"),
                DisplayName: "Blacksteel",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 8200.0,
                    StructuralStrength: 0.92,
                    Durability: 0.93,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.3,
                    MagicalConductivity: 0.25,
                    Stability: 78.0,
                    InherentEssence: 8.0),
                IconPath: "07_Steel_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Blacksteel")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_tin"),
                DisplayName: "Tin",
                Category: MaterialCategory.RefinedMetal,
                BaseProps: new MaterialProps(
                    Density: 7300.0,
                    StructuralStrength: 0.35,
                    Durability: 0.4,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.2,
                    Stability: 40.0,
                    InherentEssence: 3.0),
                IconPath: "05_Iron_Ingot",
                CategoryGroup: MaterialCategoryGroup.HeavyLayer,
                SlotsConsumed: 3,
                LayerOrder: 3,
                StructuralSwatchSprites: StubStructuralSwatch("Tin")));

            // New Wood Materials
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_yew"),
                DisplayName: "Yew Wood",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 670.0,
                    StructuralStrength: 0.55,
                    Durability: 0.6,
                    Flexibility: 0.75,
                    MagicalAffinity: 0.35,
                    MagicalConductivity: 0.25,
                    Stability: 48.0,
                    InherentEssence: 12.0),
                IconPath: "Oakwood",
                StructuralSwatchSprites: StubStructuralSwatch("Yew")));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_ebony"),
                DisplayName: "Ebony Wood",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 1100.0,
                    StructuralStrength: 0.7,
                    Durability: 0.75,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.5,
                    MagicalConductivity: 0.4,
                    Stability: 60.0,
                    InherentEssence: 18.0),
                IconPath: "Oakwood",
                StructuralSwatchSprites: StubStructuralSwatch("Ebony")));
        }
    }
}
