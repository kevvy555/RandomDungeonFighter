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
            // Metals
            _materials.Add(new MaterialDef(
                new DefinitionId("mat_iron"),
                "Iron",
                new MaterialProps(
                    Density: 7.8,
                    StructuralStrength: 0.7,
                    Durability: 0.8,
                    Flexibility: 0.3,
                    MagicalAffinity: 0.2,
                    MagicalConductivity: 0.4)));

            _materials.Add(new MaterialDef(
                new DefinitionId("mat_steel"),
                "Steel",
                new MaterialProps(
                    Density: 7.9,
                    StructuralStrength: 0.9,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.3)));

            _materials.Add(new MaterialDef(
                new DefinitionId("mat_mithril"),
                "Mithril",
                new MaterialProps(
                    Density: 3.5,
                    StructuralStrength: 1.0,
                    Durability: 1.0,
                    Flexibility: 0.6,
                    MagicalAffinity: 0.8,
                    MagicalConductivity: 0.9)));

            // Organic
            _materials.Add(new MaterialDef(
                new DefinitionId("mat_wood_oak"),
                "Oak Wood",
                new MaterialProps(
                    Density: 0.7,
                    StructuralStrength: 0.4,
                    Durability: 0.5,
                    Flexibility: 0.5,
                    MagicalAffinity: 0.3,
                    MagicalConductivity: 0.2)));

            _materials.Add(new MaterialDef(
                new DefinitionId("mat_wood_ash"),
                "Ash Wood",
                new MaterialProps(
                    Density: 0.65,
                    StructuralStrength: 0.5,
                    Durability: 0.6,
                    Flexibility: 0.7,
                    MagicalAffinity: 0.4,
                    MagicalConductivity: 0.3)));

            _materials.Add(new MaterialDef(
                new DefinitionId("mat_leather"),
                "Leather",
                new MaterialProps(
                    Density: 0.9,
                    StructuralStrength: 0.3,
                    Durability: 0.6,
                    Flexibility: 0.8,
                    MagicalAffinity: 0.1,
                    MagicalConductivity: 0.1)));

            // Exotic
            _materials.Add(new MaterialDef(
                new DefinitionId("mat_dragonbone"),
                "Dragon Bone",
                new MaterialProps(
                    Density: 2.5,
                    StructuralStrength: 0.8,
                    Durability: 0.9,
                    Flexibility: 0.4,
                    MagicalAffinity: 0.7,
                    MagicalConductivity: 0.6)));

            _materials.Add(new MaterialDef(
                new DefinitionId("mat_crystal"),
                "Crystal",
                new MaterialProps(
                    Density: 2.6,
                    StructuralStrength: 0.5,
                    Durability: 0.4,
                    Flexibility: 0.1,
                    MagicalAffinity: 1.0,
                    MagicalConductivity: 1.0)));
        }
    }
}
