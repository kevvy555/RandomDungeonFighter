using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record MaterialDef(
        DefinitionId Id,
        string DisplayName,
        MaterialProps BaseProps);

    public sealed record MaterialProps(
        double Density,
        double StructuralStrength,
        double Durability,
        double Flexibility,
        double MagicalAffinity,
        double MagicalConductivity);
}
