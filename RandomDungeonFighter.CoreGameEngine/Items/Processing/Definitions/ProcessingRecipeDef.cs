using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions
{
    /// <summary>
    /// Heat window parameters for Thermal and Purification processes (Stage 1 spec).
    /// </summary>
    public sealed record HeatWindowDef(
        double H_min,
        double H_opt,
        double H_max)
    {
        /// <summary>
        /// Validates that the heat window is properly ordered.
        /// </summary>
        public bool IsValid => H_min <= H_opt && H_opt <= H_max && H_min >= 0;

        /// <summary>
        /// Checks if the provided heat value is within the success range.
        /// </summary>
        public bool IsInRange(double heat) => heat >= H_min && heat <= H_max;

        /// <summary>
        /// Checks if the provided heat value is below minimum (underheat failure).
        /// </summary>
        public bool IsUnderheat(double heat) => heat < H_min;

        /// <summary>
        /// Checks if the provided heat value is above maximum (overheat failure).
        /// </summary>
        public bool IsOverheat(double heat) => heat > H_max;

        /// <summary>
        /// Computes normalized quality factor based on distance from optimal heat.
        /// Returns 1.0 at H_opt, degrading towards 0.0 at H_min and H_max.
        /// Stability widens the effective tolerance window.
        /// </summary>
        public double ComputeQualityFactor(double heat, double stabilityBonus = 0.0)
        {
            if (!IsInRange(heat)) return 0.0;

            // Distance from optimal as fraction of available range
            double distanceFromOpt = System.Math.Abs(heat - H_opt);
            double maxDistance = heat < H_opt 
                ? H_opt - H_min 
                : H_max - H_opt;

            if (maxDistance <= 0.0) return 1.0; // Degenerate window

            // Normalize distance (0 = perfect, 1 = edge of window)
            double normalizedDistance = distanceFromOpt / maxDistance;

            // Apply stability bonus to widen effective window
            // Higher stability reduces the penalty for deviation
            double effectiveDistance = normalizedDistance * (1.0 - stabilityBonus * 0.5);
            effectiveDistance = System.Math.Clamp(effectiveDistance, 0.0, 1.0);

            // Quality degrades quadratically from optimal
            return 1.0 - (effectiveDistance * effectiveDistance);
        }
    }

    /// <summary>
    /// Output specification for a processing recipe.
    /// </summary>
    public sealed record ProcessingOutputDef(
        DefinitionId MaterialId,
        MaterialState OutputState,
        double QuantityMultiplier,
        ProcessingTag AddTags = ProcessingTag.None,
        bool IsWasteOutput = false);

    /// <summary>
    /// Recipe definition for Stage 1 processing operations.
    /// Author-controlled mapping of input material → process → outputs.
    /// </summary>
    public sealed record ProcessingRecipeDef(
        DefinitionId Id,
        string DisplayName,
        ProcessType ProcessType,
        DefinitionId InputMaterialId,
        MaterialState RequiredInputState,
        int MinProcessedTier,
        ProcessingOutputDef PrimaryOutput,
        ProcessingOutputDef? WasteOutput = null,
        ProcessingOutputDef? ByproductOutput = null,
        HeatWindowDef? HeatWindow = null,
        double? MechanicalForceThreshold = null,
        double? StabilityIncrease = null,
        double? ExtractionEfficiency = null,
        MagicAugmentationParams? RecipeMagicOverrides = null)
    {
        /// <summary>
        /// Validates recipe consistency based on process type requirements.
        /// </summary>
        public bool IsValid => ProcessType switch
        {
            ProcessType.Mechanical => MechanicalForceThreshold.HasValue,
            ProcessType.Thermal => HeatWindow != null && HeatWindow.IsValid,
            ProcessType.Purification => HeatWindow != null && HeatWindow.IsValid && MinProcessedTier >= 1,
            ProcessType.Stabilisation => StabilityIncrease.HasValue && StabilityIncrease.Value > 0,
            ProcessType.Extraction => ExtractionEfficiency.HasValue && ExtractionEfficiency.Value > 0,
            _ => false
        };
    }

    /// <summary>
    /// Magic Augmentation parameters (tunable per station/recipe, with global fallbacks).
    /// Stage 1 spec: diminishing returns, variance, and risk.
    /// </summary>
    public sealed record MagicAugmentationParams(
        double DiminishingReturnsExponent = 0.5,
        double VarianceMultiplier = 0.15,
        double DestabilisationRiskMultiplier = 0.00008,   // Superlinear growth: Magic^1.8 * this
        double DestabilisationRiskExponent = 1.8,         // Superlinear: starts low, gets progressively worse
        double CatastrophicRiskMultiplier = 0.00001,      // Much more conservative: Magic^2.0 * this
        double CatastrophicRiskExponent = 2.0,            // Quadratic growth, capped at ~10%
        double MaxModifiersAffectedBase = 2.0)
    {
        /// <summary>
        /// Global default parameters (conservative settings).
        /// </summary>
        public static readonly MagicAugmentationParams Default = new();

        /// <summary>
        /// Computes the diminishing returns benefit from magic input.
        /// Uses power-law scaling that never caps but has decreasing marginal returns.
        /// </summary>
        public double ComputeMagicBenefit(double magicAmount)
        {
            if (magicAmount <= 0) return 0.0;
            return System.Math.Pow(magicAmount, DiminishingReturnsExponent);
        }

        /// <summary>
        /// Computes destabilisation risk (superlinear with magic).
        /// Starts very low at low magic, progressively worsens.
        /// </summary>
        public double ComputeDestabilisationRisk(double magicAmount)
        {
            if (magicAmount <= 0) return 0.0;
            return System.Math.Clamp(
                System.Math.Pow(magicAmount, DestabilisationRiskExponent) * DestabilisationRiskMultiplier,
                0.0,
                1.0);
        }

        /// <summary>
        /// Computes catastrophic failure risk (superlinear with magic, conservative cap).
        /// Starts nearly zero, very slowly increases, capped at ~10%.
        /// </summary>
        public double ComputeCatastrophicRisk(double magicAmount)
        {
            if (magicAmount <= 0) return 0.0;
            return System.Math.Clamp(
                System.Math.Pow(magicAmount, CatastrophicRiskExponent) * CatastrophicRiskMultiplier, 
                0.0001,  // Minimum non-zero risk
                0.10);   // Cap at 10%
        }

        /// <summary>
        /// Computes expected number of modifiers affected by magic.
        /// Higher magic increases chance of affecting more modifiers.
        /// </summary>
        public double ComputeExpectedModifiersAffected(double magicAmount)
        {
            if (magicAmount <= 0) return 0.0;
            // Logarithmic growth, capped at reasonable maximum
            return System.Math.Min(MaxModifiersAffectedBase * System.Math.Log(1 + magicAmount), 5.0);
        }
    }
}
