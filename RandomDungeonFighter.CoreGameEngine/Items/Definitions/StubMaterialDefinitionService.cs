using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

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

        private void InitializeSampleMaterials()
        {
            // Raw Materials (for processing)
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_ore"),
                DisplayName: "Iron Ore",
                BaseProps: new MaterialProps(
                    Density: 5.2,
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
                BaseProps: new MaterialProps(
                    Density: 2.2,
                    StructuralStrength: 0.6,
                    Durability: 0.7,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.3,
                    Stability: 55.0,
                    InherentEssence: 28.0),
                IconPath: "OgreBone"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_sand"),
                DisplayName: "Sand",
                BaseProps: new MaterialProps(
                    Density: 1.6,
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
                BaseProps: new MaterialProps(
                    Density: 7.8,
                    StructuralStrength: 0.7,
                    Durability: 0.8,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.4,
                    Stability: 60.0,
                    InherentEssence: 5.0),
                IconPath: "05_Iron_Ingot"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_steel"),
                DisplayName: "Steel",
                BaseProps: new MaterialProps(
                    Density: 7.9,
                    StructuralStrength: 0.9,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.3,
                    Stability: 70.0,
                    InherentEssence: 3.0),
                IconPath: "07_Steel_Ingot"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_mithril"),
                DisplayName: "Mithril",
                BaseProps: new MaterialProps(
                    Density: 3.5,
                    StructuralStrength: 1.0,
                    Durability: 1.0,
                    Flexibility: 0.6,
                    MagicalAffinity: 0.8,
                    MagicalConductivity: 0.9,
                    Stability: 80.0,
                    InherentEssence: 25.0),
                IconPath: "Mithril"));

            // Organic
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_oak"),
                DisplayName: "Oak Wood",
                BaseProps: new MaterialProps(
                    Density: 0.7,
                    StructuralStrength: 0.4,
                    Durability: 0.5,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.3,
                    MagicalConductivity: 0.2,
                    Stability: 40.0,
                    InherentEssence: 8.0),
                IconPath: "Oakwood"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_wood_ash"),
                DisplayName: "Ash Wood",
                BaseProps: new MaterialProps(
                    Density: 0.65,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.7,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.3,
                    Stability: 45.0,
                    InherentEssence: 10.0),
                IconPath: "AshWood"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_leather"),
                DisplayName: "Leather",
                BaseProps: new MaterialProps(
                    Density: 0.9,
                    StructuralStrength: 0.3,
                    Durability: 0.6,
                    Flexibility: 0.8,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.1,
                    Stability: 35.0,
                    InherentEssence: 2.0),
                IconPath: "Leather"));

            // Exotic
            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_dragonbone"),
                DisplayName: "Dragon Bone",
                BaseProps: new MaterialProps(
                    Density: 2.5,
                    StructuralStrength: 0.8,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.7,
                    MagicalConductivity: 0.6,
                    Stability: 75.0,
                    InherentEssence: 50.0),
                IconPath: "DragonBone"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_crystal"),
                DisplayName: "Crystal",
                BaseProps: new MaterialProps(
                    Density: 2.6,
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
                BaseProps: new MaterialProps(
                    Density: 5.1,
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
                BaseProps: new MaterialProps(
                    Density: 5.0,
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
                BaseProps: new MaterialProps(
                    Density: 7.8,
                    StructuralStrength: 0.75,
                    Durability: 0.85,
                    Flexibility: 0.35,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.4,
                    Stability: 62.0,
                    InherentEssence: 4.0),
                IconPath: "05_Iron_Ingot"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_refined_iron_ingot"),
                DisplayName: "Refined Iron Ingot",
                BaseProps: new MaterialProps(
                    Density: 7.85,
                    StructuralStrength: 0.82,
                    Durability: 0.9,
                    Flexibility: 0.38,
                    MagicalAffinity: 0.22,
                    MagicalConductivity: 0.42,
                    Stability: 68.0,
                    InherentEssence: 3.5),
                IconPath: "06_Refined_Iron_Ingot"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_slag"),
                DisplayName: "Slag",
                BaseProps: new MaterialProps(
                    Density: 3.0,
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
                BaseProps: new MaterialProps(
                    Density: 7.0,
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
                BaseProps: new MaterialProps(
                    Density: 7.9,
                    StructuralStrength: 0.9,
                    Durability: 0.95,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.15,
                    MagicalConductivity: 0.45,
                    Stability: 75.0,
                    InherentEssence: 3.0),
                IconPath: "06_Refined_Iron_Ingot"));

            _materials.Add(new MaterialDef(
                Id: new DefinitionId("mat_iron_impurities"),
                DisplayName: "Iron Impurities",
                BaseProps: new MaterialProps(
                    Density: 4.5,
                    StructuralStrength: 0.2,
                    Durability: 0.15,
                    Flexibility: 0.05,
                    MagicalAffinity: 0.05,
                    MagicalConductivity: 0.1,
                    Stability: 30.0,
                    InherentEssence: 0.2),
                IconPath: "IronImpurities"));
        }
    }
}
