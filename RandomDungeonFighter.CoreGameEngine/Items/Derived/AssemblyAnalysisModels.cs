using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    /// <summary>
    /// Design-time analysis results shown in the Assembly Canvas summary panel.
    /// These are preview estimates — actual combat-time values may differ.
    /// </summary>
    public sealed record AssemblyAnalysisResult(
        // Stress analysis
        double GravityStress,
        double DesignLoadStress,
        double PhysicalTolerance,
        double StressHeadroom,
        string StressRating,

        // Magic dependency analysis
        bool IsMagicDependent,
        int MagicDependentJointCount,
        double EstimatedReinforcementCostPerHit,
        double EstimatedPassiveDrainPerMinute,
        double AvgConductivity,
        double AvgAffinity,

        // Instability risk analysis
        double TotalPartInstability,
        double AvgPartInstability,
        string InstabilityRating,
        double InstabilityHeadroom,

        // Per-connection stress breakdown
        IReadOnlyList<ConnectionStressEntry> ConnectionStresses);

    public sealed record ConnectionStressEntry(
        string ParentPartName,
        string ChildPartName,
        double GravityStress,
        double DesignLoadStress,
        double Tolerance,
        string Rating);
}
