using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record MaterialDef(
        DefinitionId Id,
        string DisplayName,
        MaterialProps BaseProps,
        string? IconPath = null,
        uint MapColor = 0); // Packed ARGB colour for the 2D tile map (0 = use default)

    /// <summary>
    /// Base material properties (Stage 1 spec - updated to include Stability and InherentEssence).
    /// </summary>
    public sealed record MaterialProps(
        double Density,
        double StructuralStrength,
        double Durability,
        double Flexibility,
        double MagicalAffinity,
        double MagicalConductivity,
        double Stability,
        double InherentEssence);
}
