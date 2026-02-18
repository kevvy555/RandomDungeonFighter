using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Materials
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
