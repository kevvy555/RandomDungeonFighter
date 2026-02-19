using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Materials
{
    /// <summary>
    /// Effective material properties after aggregation + quality/treatment modifiers.
    /// </summary>
    public sealed record EffectiveMaterialProps(
        double Density,
        double StructuralStrength,
        double Durability,
        double Flexibility,
        double MagicalAffinity,
        double MagicalConductivity);

    public sealed record AggregatedMaterialResult(
        DefinitionId PrimaryMaterialId,
        EffectiveMaterialProps Effective);
}
