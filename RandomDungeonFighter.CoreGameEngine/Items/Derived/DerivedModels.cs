namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    public sealed record ItemDerivedStats(
        double TotalMass,
        double CenterOfMassX,
        double CenterOfMassY,
        double RotationalInertia,
        int ComplexityScore,
        double HandlingDemand,
        bool IsMagicDependent,
        double DamagePotential,
        double AttackSpeedFactor,
        double EstimatedLifeforceDrainPerHit,
        double EstimatedPassiveDrainPerMinute,
        int InstabilityRiskIndicator,
        double OverallCondition01,
        string ConditionLabel);

    public sealed record EncumbranceDerived(
        double TotalCarriedMass,
        double CarryCapacity,
        double EncumbranceRatio,
        double MovementSpeedMultiplier,
        double StaminaRegenMultiplier,
        double LifeforceRegenMultiplier);
}
