using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record EffectDef(
        DefinitionId Id,
        string DisplayName,
        EffectCategory Category,
        TriggerType Trigger,
        StackingRule StackingRule,
        int MaxStacks,
        EffectMagnitude Magnitude,
        IReadOnlyList<ScalingInput> ScalingInputs,
        ResourceCost? ResourceCost,
        InstabilityImpact? InstabilityImpact);

    public sealed record EffectMagnitude(
        double Flat,
        double Multiplier,
        double ArmorPenetration,
        ElementalOverlay? Elemental);

    public sealed record ElementalOverlay(string ElementId, double Amount);

    public enum ScalingInput
    {
        EdgeMass,
        Leverage,
        StrikeIntensity,
        AmplificationMagnitude,
        InstabilityLevel,
        HandlingRatio,
        ComplexityScore,
        MaterialQuality,
        AssemblyQuality
    }

    public sealed record ResourceCost(double LifeforceCost, double StaminaCost);

    public sealed record InstabilityImpact(double AddedPerTrigger, double AddedPerSecondPassive);
}
