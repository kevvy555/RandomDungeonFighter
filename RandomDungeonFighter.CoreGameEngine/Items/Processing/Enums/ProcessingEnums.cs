namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums
{
    /// <summary>
    /// Stage 1 Processing Types (deterministic operations).
    /// </summary>
    public enum ProcessType
    {
        /// <summary>
        /// Physical transformation: Solid ↔ Granular (crush/grind or compact/press).
        /// Deterministic, no quality improvement, preserves purity.
        /// </summary>
        Mechanical,

        /// <summary>
        /// Heat-based state conversion with heat window model (H_min, H_opt, H_max).
        /// May produce waste byproducts and improve properties via refined template output.
        /// </summary>
        Thermal,

        /// <summary>
        /// Impurity removal + condensation (thermal subtype with Tier ≥ 1 gating).
        /// Splits output into purified primary + impurity byproduct.
        /// </summary>
        Purification,

        /// <summary>
        /// Permanent Stability increase (deterministic, safe, no catastrophic outcomes).
        /// </summary>
        Stabilisation,

        /// <summary>
        /// Extract Inherent Essence as Energy-state output (deterministic, non-augmentable).
        /// </summary>
        Extraction
    }

    /// <summary>
    /// Processing outcome classification.
    /// </summary>
    public enum ProcessOutcome
    {
        /// <summary>
        /// Process succeeded with expected outputs.
        /// </summary>
        Success,

        /// <summary>
        /// Process failed but input is preserved (e.g., underheat, force threshold not met).
        /// </summary>
        FailedInputPreserved,

        /// <summary>
        /// Process failed and input was consumed into waste (e.g., overheat).
        /// </summary>
        FailedInputRuined,

        /// <summary>
        /// Magic augmentation caused destabilisation, producing warped output.
        /// </summary>
        Destabilised,

        /// <summary>
        /// Rare catastrophic failure: material destroyed, backlash event occurs.
        /// </summary>
        Catastrophic
    }
}
