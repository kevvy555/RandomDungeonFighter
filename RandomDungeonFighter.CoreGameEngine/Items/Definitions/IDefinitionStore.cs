using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public interface IDefinitionStore
    {
        DefinitionVersion DefinitionVersion { get; }
        HardLimitsDef Limits { get; }

        MaterialDef GetMaterial(DefinitionId id);
        PartDef GetPart(DefinitionId id);
        EffectDef GetEffect(DefinitionId id);
        SkillDef GetSkill(DefinitionId id);
        ProcessingRecipeDef GetProcessingRecipe(DefinitionId id);
        ProcessingStationDef GetProcessingStation(DefinitionId id);

        bool TryGetMaterial(DefinitionId id, out MaterialDef material);
        bool TryGetPart(DefinitionId id, out PartDef part);
        bool TryGetEffect(DefinitionId id, out EffectDef effect);
        bool TryGetSkill(DefinitionId id, out SkillDef skill);
        bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe);
        bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station);

        /// <summary>
        /// Gets all registered material definitions.
        /// </summary>
        IReadOnlyList<MaterialDef> GetAllMaterials();

        /// <summary>
        /// Gets all registered part definitions.
        /// </summary>
        IReadOnlyList<PartDef> GetAllParts();

        /// <summary>
        /// Gets all recipes that can process the specified material.
        /// </summary>
        IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId);

        /// <summary>
        /// Gets the recipe for processing a specific material with a specific process type.
        /// Returns null if no matching recipe exists.
        /// </summary>
        ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType);

        /// <summary>
        /// Gets all available process types for a given material.
        /// </summary>
        IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId);
    }
}
