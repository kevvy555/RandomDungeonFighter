using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using System;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Services
{
    /// <summary>
    /// Computes derived quality score from effective material properties.
    /// Stage 1 spec requirement: No stored MQ, quality is computed deterministically.
    /// </summary>
    public static class MaterialQualityCalculator
    {
        /// <summary>
        /// Default weights for quality calculation (tunable per discipline/material family if needed).
        /// </summary>
        public sealed record QualityWeights(
            double StructuralStrengthWeight = 0.20,
            double DurabilityWeight = 0.20,
            double FlexibilityWeight = 0.15,
            double MagicalAffinityWeight = 0.15,
            double MagicalConductivityWeight = 0.15,
            double StabilityWeight = 0.15)
        {
            public static readonly QualityWeights Default = new();

            /// <summary>
            /// Validates that weights sum to approximately 1.0.
            /// </summary>
            public bool IsNormalized
            {
                get
                {
                    double sum = StructuralStrengthWeight + DurabilityWeight + FlexibilityWeight +
                                MagicalAffinityWeight + MagicalConductivityWeight + StabilityWeight;
                    return Math.Abs(sum - 1.0) < 0.01;
                }
            }
        }

        /// <summary>
        /// Computes a normalized quality score [0..1] from effective properties.
        /// Monotonic with respect to each contributor (improving any property increases quality).
        /// </summary>
        public static double ComputeQualityScore(
            ProcessedMaterialProps props,
            QualityWeights? weights = null)
        {
            weights ??= QualityWeights.Default;

            // Normalize each property to [0..1] range (assuming reasonable max values)
            // These max values could be configurable per game balance
            const double maxStructuralStrength = 100.0;
            const double maxDurability = 100.0;
            const double maxFlexibility = 100.0;
            const double maxMagicalAffinity = 100.0;
            const double maxMagicalConductivity = 100.0;
            const double maxStability = 100.0;

            double normStrength = Math.Clamp(props.StructuralStrength / maxStructuralStrength, 0.0, 1.0);
            double normDurability = Math.Clamp(props.Durability / maxDurability, 0.0, 1.0);
            double normFlexibility = Math.Clamp(props.Flexibility / maxFlexibility, 0.0, 1.0);
            double normAffinity = Math.Clamp(props.MagicalAffinity / maxMagicalAffinity, 0.0, 1.0);
            double normConductivity = Math.Clamp(props.MagicalConductivity / maxMagicalConductivity, 0.0, 1.0);
            double normStability = Math.Clamp(props.Stability / maxStability, 0.0, 1.0);

            // Weighted sum
            double qualityScore =
                normStrength * weights.StructuralStrengthWeight +
                normDurability * weights.DurabilityWeight +
                normFlexibility * weights.FlexibilityWeight +
                normAffinity * weights.MagicalAffinityWeight +
                normConductivity * weights.MagicalConductivityWeight +
                normStability * weights.StabilityWeight;

            return Math.Clamp(qualityScore, 0.0, 1.0);
        }

        /// <summary>
        /// Computes a human-readable quality grade from the quality score.
        /// </summary>
        public static string GetQualityGrade(double qualityScore)
        {
            return qualityScore switch
            {
                >= 0.95 => "Legendary",
                >= 0.85 => "Epic",
                >= 0.75 => "Superior",
                >= 0.60 => "Fine",
                >= 0.40 => "Common",
                >= 0.20 => "Poor",
                _ => "Trash"
            };
        }

        /// <summary>
        /// Computes a numeric quality tier (0-10) for recipe gating or comparison.
        /// </summary>
        public static int GetQualityTier(double qualityScore)
        {
            return (int)Math.Floor(qualityScore * 10.0);
        }
    }
}
