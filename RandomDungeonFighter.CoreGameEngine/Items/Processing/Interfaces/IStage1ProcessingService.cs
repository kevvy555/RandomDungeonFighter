using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces
{
    /// <summary>
    /// Stage 1 Material Processing Service.
    /// Handles all single-material transformation operations: 
    /// Mechanical, Thermal, Purification, Stabilisation, and Extraction.
    /// </summary>
    public interface IStage1ProcessingService
    {
        /// <summary>
        /// Process a single material instance according to a recipe.
        /// </summary>
        Stage1ProcessResult Process(Stage1ProcessRequest request, IDefinitionStore defs);

        /// <summary>
        /// Validates a processing request without executing it.
        /// Useful for UI feedback and gating checks.
        /// </summary>
        Stage1ValidationResult ValidateRequest(Stage1ProcessRequest request, IDefinitionStore defs);

        /// <summary>
        /// Computes predicted outcome metrics for UI display (deterministic only).
        /// Returns null if magic augmentation is applied (unpredictable).
        /// </summary>
        ProcessingMetrics? PredictOutcome(Stage1ProcessRequest request, IDefinitionStore defs);
    }

    /// <summary>
    /// Validation result for a processing request.
    /// </summary>
    public sealed record Stage1ValidationResult(
        bool IsValid,
        string? ErrorMessage = null,
        string? WarningMessage = null)
    {
        public static readonly Stage1ValidationResult Valid = new(true);
        
        public static Stage1ValidationResult Error(string message) => new(false, ErrorMessage: message);
        
        public static Stage1ValidationResult Warning(string message) => new(true, WarningMessage: message);
    }
}
