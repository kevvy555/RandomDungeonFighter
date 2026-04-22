using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing;

/// <summary>
/// Auto-generated recipe that converts a scrap object back into usable material.
/// Yield factor of 0.9 (90%) per reprocessing step; full chain from raw material
/// yields approximately 55% net recovery.
/// </summary>
public sealed class ScrapProcessingRecipe
{
    /// <summary>Default material recovery ratio per reprocessing step.</summary>
    public const double DefaultYieldFactor = 0.9;

    /// <summary>Material that will be recovered from the scrap.</summary>
    public DefinitionId MaterialId { get; init; }

    /// <summary>
    /// Mass of the scrap input (kg). Output mass = <see cref="InputMassKg"/> * <see cref="YieldFactor"/>.
    /// </summary>
    public double InputMassKg { get; init; }

    /// <summary>
    /// Fraction of input mass recovered as usable material (0.0–1.0).
    /// Defaults to <see cref="DefaultYieldFactor"/> (0.9).
    /// </summary>
    public double YieldFactor { get; init; } = DefaultYieldFactor;

    /// <summary>Output mass of recovered material (kg).</summary>
    public double OutputMassKg => InputMassKg * YieldFactor;

    /// <summary>
    /// Minimum crafting skill required to execute this recipe.
    /// 0 = any character can process it.
    /// </summary>
    public double RequiredCraftingSkill { get; init; }

    /// <summary>Game-seconds required to process this scrap.</summary>
    public double ProcessingDurationGameSeconds { get; init; } = 5.0;

    /// <summary>
    /// Creates a standard scrap processing recipe for the given material and mass.
    /// </summary>
    public static ScrapProcessingRecipe FromScrap(DefinitionId materialId, double scrapMassKg,
        double requiredSkill = 0.0, double durationSeconds = 5.0) =>
        new()
        {
            MaterialId = materialId,
            InputMassKg = scrapMassKg,
            YieldFactor = DefaultYieldFactor,
            RequiredCraftingSkill = requiredSkill,
            ProcessingDurationGameSeconds = durationSeconds
        };
}
