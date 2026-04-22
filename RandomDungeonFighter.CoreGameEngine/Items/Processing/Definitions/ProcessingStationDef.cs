using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions
{
    /// <summary>
    /// Processing station definition.
    /// Stations provide base capabilities and magic augmentation parameters.
    /// </summary>
    public sealed record ProcessingStationDef(
        DefinitionId Id,
        string DisplayName,
        ProcessType[] SupportedProcessTypes,
        MagicAugmentationParams MagicParams,
        double BaseEfficiencyMultiplier = 1.0,
        double MaxHeatCapacity = 1000.0)
    {
        /// <summary>
        /// Checks if this station supports the given process type.
        /// </summary>
        public bool SupportsProcessType(ProcessType type) => 
            System.Array.IndexOf(SupportedProcessTypes, type) >= 0;
    }
}
