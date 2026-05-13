using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Stub definition store that wraps our existing stub services for testing.
    /// This bridges the gap between UI stub services and Core's IDefinitionStore interface.
    /// </summary>
    public sealed class StubDefinitionStore : IDefinitionStore
    {
        private readonly StubPartDefinitionService _partService;
        private readonly StubMaterialDefinitionService _materialService;
        private readonly Dictionary<DefinitionId, PartDef> _partDefs = new();

        public DefinitionVersion DefinitionVersion { get; } = new DefinitionVersion("v1.0");

        public HardLimitsDef Limits { get; } = new HardLimitsDef(
            MaxTotalParts: 50,
            MaxStructuralParts: 20,
            MaxFinishingParts: 15,
            MaxAugmentParts: 30,
            MaxMajorLinks: 100,
            MaxMajorDepth: 10,
            MaxCycles: 5,
            MaxMultiFinishingPerMajorAnchor: 3,
            MaxAugmentsPerHostPart: 8,
            MaxAugmentNestingDepth: 3,
            MaxTotalAugments: 30,
            MaxActiveAmplifiers: 10,
            MaxReinforcementMultiplierPerJoint: 3.0,
            MaxPassiveDrainFractionPerMinute: 0.5,
            InstabilityMax: 1000,
            InstabilityCriticalThreshold: 750,
            InstabilityCollapseThreshold: 900,
            MaxPartScaleMultiplier: 3.0,
            MaxItemExtentTiles: 10.0,
            MaxItemMass: 500.0,
            MQMin: 0,
            MQMax: 100,
            AQMin: 0,
            AQMax: 100,
            MaxStrengthMultiplierFromMQ: 2.0,
            MaxDurabilityMultiplierFromMQ: 2.0,
            MaxConductivityMultiplierFromMQ: 2.0,
            MaxDensityReductionFromMQ: 0.5,
            MaxAnchorToleranceMultiplierFromAQ: 2.0,
            MaxHandlingDemandReductionFromAQ: 0.5,
            MaxReinforcementDrainReductionFromAQ: 0.5,
            MaxEdgePrecisionBonusFromAQ: 0.3,
            MaxSimultaneousStatusEffectsFromItem: 10,
            MaxStacksPerEffectType: 5,
            MaxTotalDamageMultiplierFromEffects: 3.0,
            MaxOnHitLifeforceRestoreFraction: 0.2,
            MinHandlingRatioToInitiateAttack: 0.5,
            ReinforcementLifeforceCostPerStress: 0.1,
            MaxDetachCascadeIterations: 10,
            MaxStress: 1000.0
        );

        public StubDefinitionStore(StubPartDefinitionService partService, StubMaterialDefinitionService materialService)
        {
            _partService = partService;
            _materialService = materialService;

            RefreshPartDefs();
            _partService.PartsChanged += RefreshPartDefs;
        }

        private void RefreshPartDefs()
        {
            _partDefs.Clear();
            foreach (var partDef in _partService.GetAllPartDefs())
                _partDefs[partDef.Id] = partDef;
        }

        public MaterialDef GetMaterial(DefinitionId id)
        {
            // Handle empty/unassigned materials with a sensible default for testing
            if (string.IsNullOrEmpty(id.Value))
            {
                return CreateDefaultMaterial();
            }
            
            var material = _materialService.GetMaterialById(id);
            if (material == null)
            {
                // Return default instead of throwing to keep UI testing smooth
                return CreateDefaultMaterial();
            }
            return material;
        }

        public PartDef GetPart(DefinitionId id)
        {
            if (!_partDefs.TryGetValue(id, out var part))
                throw new InvalidOperationException($"Part {id} not found");
            return part;
        }

        public EffectDef GetEffect(DefinitionId id)
        {
            throw new NotImplementedException("Effects not implemented in stub");
        }

        public SkillDef GetSkill(DefinitionId id)
        {
            throw new NotImplementedException("Skills not implemented in stub");
        }

        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id)
        {
            throw new NotImplementedException("Processing recipes not implemented in stub");
        }

        public ProcessingStationDef GetProcessingStation(DefinitionId id)
        {
            throw new NotImplementedException("Processing stations not implemented in stub");
        }

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            if (string.IsNullOrEmpty(id.Value))
            {
                material = CreateDefaultMaterial();
                return true;
            }
            
            material = _materialService.GetMaterialById(id);
            if (material == null)
            {
                material = CreateDefaultMaterial();
                return true;
            }
            return true;
        }

        public bool TryGetPart(DefinitionId id, out PartDef part)
        {
            return _partDefs.TryGetValue(id, out part);
        }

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
        {
            // Return example recipes for testing
            recipe = id.Value switch
            {
                "recipe_smelt_iron_ore" => ExampleProcessingRecipes.SmeltIronOre,
                "recipe_smelt_iron_ore_powder" => ExampleProcessingRecipes.SmeltIronOrePowder,
                "recipe_crush_iron_ore" => ExampleProcessingRecipes.CrushIronOre,
                "recipe_purify_mithril" => ExampleProcessingRecipes.PurifyMithril,
                "recipe_purify_molten_iron" => ExampleProcessingRecipes.PurifyMoltenIron,
                "recipe_stabilize_dragonbone" => ExampleProcessingRecipes.StabilizeDragonbone,
                "recipe_extract_crystal_essence" => ExampleProcessingRecipes.ExtractCrystalEssence,
                "recipe_forge_starsteel" => ExampleProcessingRecipes.ForgeStarsteelWithMagic,
                _ => null
            };
            return recipe != null;
        }

        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station)
        {
            station = null;
            return false;
        }

        /// <summary>
        /// Gets all available processing recipes (stub returns example recipes).
        /// </summary>
        private IEnumerable<ProcessingRecipeDef> GetAllRecipes()
        {
            yield return ExampleProcessingRecipes.CrushIronOre;
            yield return ExampleProcessingRecipes.SmeltIronOre;
            yield return ExampleProcessingRecipes.SmeltIronOrePowder;
            yield return ExampleProcessingRecipes.PurifyMoltenIron;
            yield return ExampleProcessingRecipes.PurifyMithril;
            yield return ExampleProcessingRecipes.StabilizeDragonbone;
            yield return ExampleProcessingRecipes.ExtractCrystalEssence;
            yield return ExampleProcessingRecipes.ForgeStarsteelWithMagic;
        }

        /// <summary>
        /// Gets all recipes that can process the specified material.
        /// </summary>
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId)
        {
            foreach (var recipe in GetAllRecipes())
            {
                if (recipe.InputMaterialId == materialId)
                {
                    yield return recipe;
                }
            }
        }

        /// <summary>
        /// Gets the recipe for processing a specific material with a specific process type.
        /// Returns null if no matching recipe exists.
        /// </summary>
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType)
        {
            foreach (var recipe in GetAllRecipes())
            {
                if (recipe.InputMaterialId == materialId && recipe.ProcessType == processType)
                {
                    return recipe;
                }
            }
            return null;
        }

        /// <summary>
        /// Gets all available process types for a given material.
        /// </summary>
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId)
        {
            var processTypes = new HashSet<ProcessType>();
            foreach (var recipe in GetAllRecipes())
            {
                if (recipe.InputMaterialId == materialId)
                {
                    processTypes.Add(recipe.ProcessType);
                }
            }
            return processTypes;
        }

        /// <summary>
        /// Gets all available materials for testing UI dropdowns.
        /// </summary>
        public IReadOnlyList<MaterialDef> GetAllMaterials()
        {
            return _materialService.GetAllMaterials();
        }

        public IReadOnlyList<PartDef> GetAllParts()
        {
            return _partDefs.Values.ToList();
        }

        private static MaterialDef CreateDefaultMaterial()
        {
            // Placeholder material for parts without materials assigned
            return new MaterialDef(
                Id: new DefinitionId("placeholder_material"),
                DisplayName: "Unassigned Material",
                BaseProps: new MaterialProps(
                    Density: 5000.0,
                    StructuralStrength: 50.0,
                    Durability: 50.0,
                    Flexibility: 50.0,
                    MagicalAffinity: 0.0,
                    MagicalConductivity: 0.0,
                    Stability: 50.0,
                    InherentEssence: 10.0
                )
            );
        }
    }
}
