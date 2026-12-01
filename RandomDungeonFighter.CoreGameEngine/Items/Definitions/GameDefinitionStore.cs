using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// JSON-backed definition store. Loads materials, recipes, stations, and limits
    /// from a definitions.json file. Falls back to seed data on first run.
    /// Integrates with StubPartDefinitionService for user-authored parts.
    /// </summary>
    public sealed class GameDefinitionStore : IDefinitionStore
    {
        private readonly StubPartDefinitionService _partService;
        private readonly bool _physicalCatalogue;
        private readonly Dictionary<DefinitionId, MaterialDef> _materials = new();
        private readonly Dictionary<DefinitionId, ProcessingRecipeDef> _recipes = new();
        private readonly Dictionary<DefinitionId, ProcessingStationDef> _stations = new();
        private readonly Dictionary<DefinitionId, PartDef> _partDefs = new();

        public DefinitionVersion DefinitionVersion { get; } = new DefinitionVersion("v1.0");
        public HardLimitsDef Limits { get; }

        public GameDefinitionStore(GameDefinitionsDocument doc, StubPartDefinitionService partService, bool physicalCatalogue = false)
        {
            _partService = partService;
            _physicalCatalogue = physicalCatalogue;
            Limits = doc.HardLimits ?? DefaultHardLimits.Create();

            var seeds = physicalCatalogue ? GameDataSeeder.CreateSeedDocument().Materials.ToDictionary(m=>m.Id) : null;
            foreach (var m in doc.Materials)
            {
                // Seed catalogue values below 100 are authored in g/cm3 (except explicitly
                // SI-valued entries such as blood). Existing SI overrides stay unchanged.
                var legacy = seeds is not null && seeds.TryGetValue(m.Id,out var seed) &&
                    seed.BaseProps.Density < 100 && m.BaseProps.Density < 100;
                _materials[m.Id] = physicalCatalogue ? m with
                {
                    PhysicalDensityKgPerM3 = m.PhysicalDensityKgPerM3 ?? m.BaseProps.Density * (legacy ? 1000 : 1)
                } : m;
            }

            foreach (var r in doc.Recipes)
                _recipes[r.Id] = r;

            foreach (var s in doc.Stations)
                _stations[s.Id] = s;

            RefreshPartDefs();
            _partService.PartsChanged += RefreshPartDefs;
        }

        private void RefreshPartDefs()
        {
            _partDefs.Clear();
            foreach (var partDef in _partService.GetAllPartDefs())
                _partDefs[partDef.Id] = _physicalCatalogue ? partDef with
                { MetresPerAuthoringUnit = global::RandomDungeonFighter.CoreGameEngine.Items.PhysicalItemMeasurements.CatalogueMetresPerUnit } : partDef;
        }

        // === Get (throws on missing) ===

        public MaterialDef GetMaterial(DefinitionId id)
        {
            if (string.IsNullOrEmpty(id.Value))
                return CreateDefaultMaterial();

            return _materials.TryGetValue(id, out var mat) ? mat : CreateDefaultMaterial();
        }

        public PartDef GetPart(DefinitionId id)
        {
            if (!_partDefs.TryGetValue(id, out var part))
                throw new InvalidOperationException($"Part {id} not found");
            return part;
        }

        public EffectDef GetEffect(DefinitionId id)
            => throw new NotImplementedException("Effects not yet implemented");

        public SkillDef GetSkill(DefinitionId id)
            => throw new NotImplementedException("Skills not yet implemented");

        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id)
        {
            if (!_recipes.TryGetValue(id, out var recipe))
                throw new InvalidOperationException($"Recipe {id} not found");
            return recipe;
        }

        public ProcessingStationDef GetProcessingStation(DefinitionId id)
        {
            if (!_stations.TryGetValue(id, out var station))
                throw new InvalidOperationException($"Station {id} not found");
            return station;
        }

        // === TryGet (safe lookups) ===

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            if (string.IsNullOrEmpty(id.Value))
            {
                material = CreateDefaultMaterial();
                return true;
            }

            if (_materials.TryGetValue(id, out material))
                return true;

            material = CreateDefaultMaterial();
            return true;
        }

        public bool TryGetPart(DefinitionId id, out PartDef part)
            => _partDefs.TryGetValue(id, out part);

        public bool TryGetEffect(DefinitionId id, out EffectDef effect)
        {
            effect = null;
            return false;
        }

        public bool TryGetSkill(DefinitionId id, out SkillDef skill)
        {
            skill = null;
            return false;
        }

        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe)
            => _recipes.TryGetValue(id, out recipe);

        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station)
            => _stations.TryGetValue(id, out station);

        // === Collection queries ===

        public IReadOnlyList<MaterialDef> GetAllMaterials()
            => _materials.Values.ToList();

        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId)
            => _recipes.Values.Where(r => r.InputMaterialId == materialId);

        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType)
            => _recipes.Values.FirstOrDefault(r => r.InputMaterialId == materialId && r.ProcessType == processType);

        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId)
        {
            var processTypes = new HashSet<ProcessType>();
            foreach (var recipe in _recipes.Values)
            {
                if (recipe.InputMaterialId == materialId)
                    processTypes.Add(recipe.ProcessType);
            }
            return processTypes;
        }

        private static MaterialDef CreateDefaultMaterial()
        {
            return new MaterialDef(
                Id: new DefinitionId("placeholder_material"),
                DisplayName: "Unassigned Material",
                BaseProps: new MaterialProps(
                    Density: 5.0, StructuralStrength: 50.0, Durability: 50.0, Flexibility: 50.0,
                    MagicalAffinity: 0.0, MagicalConductivity: 0.0, Stability: 50.0, InherentEssence: 10.0));
        }
    }
}
