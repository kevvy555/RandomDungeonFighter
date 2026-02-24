using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record MaterialDef(
        DefinitionId Id,
        string DisplayName,
        MaterialProps BaseProps,
        string? IconPath = null); // Path to icon in atlas or texture file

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
