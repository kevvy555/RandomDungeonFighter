using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical
{
    /// <summary>
    /// Lightweight, display-friendly summary of all <see cref="WorldObjects.ResourceChunkEntity"/>
    /// instances with a given material. Aggregates mass, purity and yield across chunks
    /// for UI display (inventory panels, material pickers).
    /// Replaces the legacy <c>MaterialStack</c> view-model role.
    /// </summary>
    public sealed record MaterialSummary(
        DefinitionId MaterialId,
        double TotalMass,
        double TotalVolume,
        double AveragePurity,
        double AverageYield,
        int MQ);
}
