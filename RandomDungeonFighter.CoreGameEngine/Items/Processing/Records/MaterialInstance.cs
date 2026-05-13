using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Records
{

    /// <summary>
    /// Effective properties computed after processing (Stage 1 spec requirement).
    /// Includes all base material properties plus Stability and InherentEssence.
    /// </summary>
    public sealed record ProcessedMaterialProps(
        double Density,
        double StructuralStrength,
        double Durability,
        double Flexibility,
        double MagicalAffinity,
        double MagicalConductivity,
        double Stability,
        double InherentEssence);

    /// <summary>
    /// A material instance is the unit that moves through processing and crafting (Stage 1 spec).
    /// This is the processing/crafting primitive, distinct from MaterialStack (inventory primitive).
    /// <para><see cref="MassKg"/> is kilograms of material. <see cref="Volume"/> is cubic metres of space
    /// for UI and workshop bookkeeping (Stage 1 splits conserve total input volume across outputs).</para>
    /// </summary>
    public sealed record MaterialInstance(
        DefinitionId MaterialId,
        MaterialState State,
        double MassKg,
        double Volume,
        double Purity,
        int ProcessedTier,
        ProcessingTag Tags,
        ProcessedMaterialProps EffectiveProps,
        double? WarpedSeverity = null,
        double Yield = 1.0)
    {
        /// <summary>
        /// Validates that Yield is in valid range [0..1].
        /// </summary>
        public bool IsValidYield => Yield is >= 0.0 and <= 1.0;

        /// <summary>
        /// Returns an estimated yield grade for display purposes.
        /// The player cannot see the exact yield value.
        /// </summary>
        public string EstimatedYieldGrade => Yield switch
        {
            >= 0.67 => "High",
            >= 0.34 => "Medium",
            _ => "Low"
        };
        /// <summary>
        /// Validates that Purity is in valid range [0..1].
        /// </summary>
        public bool IsValidPurity => Purity is >= 0.0 and <= 1.0;

        /// <summary>
        /// Validates that WarpedSeverity (if present) is in valid range [0..1].
        /// </summary>
        public bool IsValidWarpedSeverity => WarpedSeverity is null or >= 0.0 and <= 1.0;

        /// <summary>
        /// Checks if this material has the Warped tag.
        /// </summary>
        public bool IsWarped => Tags.HasFlag(ProcessingTag.Warped);

        /// <summary>
        /// Checks if this material has been stabilized.
        /// </summary>
        public bool IsStabilized => Tags.HasFlag(ProcessingTag.Stabilized);

        /// <summary>
        /// Checks if this material has been purified.
        /// </summary>
        public bool IsPurified => Tags.HasFlag(ProcessingTag.Purified);

        /// <summary>
        /// Checks if this material is waste/byproduct.
        /// </summary>
        public bool IsWaste => Tags.HasFlag(ProcessingTag.Waste);
    }
}
