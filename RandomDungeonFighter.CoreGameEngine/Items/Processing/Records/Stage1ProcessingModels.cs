using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Records
{
    /// <summary>
    /// Request to process a single material instance through Stage 1 processing.
    /// </summary>
    public sealed record Stage1ProcessRequest(
        EntityId ProcessorId,
        MaterialInstance Input,
        DefinitionId RecipeId,
        EntityId? StationId = null,
        double MagicAugmentationAmount = 0.0,
        double? HeatSetting = null,
        double? ForceSetting = null,
        int? RandomSeed = null);

    /// <summary>
    /// Result of a Stage 1 processing operation.
    /// </summary>
    public sealed record Stage1ProcessResult(
        ProcessOutcome Outcome,
        MaterialInstance? PrimaryOutput = null,
        MaterialInstance? WasteOutput = null,
        MaterialInstance? ByproductOutput = null,
        IReadOnlyList<string>? WarningMessages = null,
        IReadOnlyList<IGameEvent>? Events = null,
        ProcessingMetrics? Metrics = null)
    {
        /// <summary>
        /// Indicates if the process was successful (produced primary output).
        /// </summary>
        public bool IsSuccess => Outcome == ProcessOutcome.Success;

        /// <summary>
        /// Indicates if the input was preserved (can retry).
        /// </summary>
        public bool InputPreserved => Outcome == ProcessOutcome.FailedInputPreserved;

        /// <summary>
        /// Indicates if this was a catastrophic failure.
        /// </summary>
        public bool IsCatastrophic => Outcome == ProcessOutcome.Catastrophic;
    }

    /// <summary>
    /// Processing metrics for UI feedback and debugging.
    /// </summary>
    public sealed record ProcessingMetrics(
        double QualityFactor,
        double YieldFactor,
        double ActualHeat,
        double DestabilisationRisk,
        double CatastrophicRisk,
        int ModifiersAffected,
        double MagicBenefitApplied,
        double VarianceRoll)
    {
        /// <summary>
        /// Creates metrics for a deterministic (non-magic) process.
        /// </summary>
        public static ProcessingMetrics Deterministic(double qualityFactor, double yieldFactor, double actualHeat = 0.0)
        {
            return new ProcessingMetrics(
                QualityFactor: qualityFactor,
                YieldFactor: yieldFactor,
                ActualHeat: actualHeat,
                DestabilisationRisk: 0.0,
                CatastrophicRisk: 0.0,
                ModifiersAffected: 0,
                MagicBenefitApplied: 0.0,
                VarianceRoll: 0.0);
        }
    }
}
