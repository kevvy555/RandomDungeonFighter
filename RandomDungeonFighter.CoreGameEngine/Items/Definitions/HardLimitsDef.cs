namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record HardLimitsDef(
        // Structural graph caps
        int MaxTotalParts,
        int MaxStructuralParts,
        int MaxFinishingParts,
        int MaxAugmentParts,
        int MaxMajorLinks,
        int MaxMajorDepth,
        int MaxCycles,
        int MaxMultiFinishingPerMajorAnchor,

        // Augments
        int MaxAugmentsPerHostPart,
        int MaxAugmentNestingDepth,
        int MaxTotalAugments,

        // Magic
        int MaxActiveAmplifiers,
        double MaxReinforcementMultiplierPerJoint,
        double MaxPassiveDrainFractionPerMinute,
        int InstabilityMax,
        int InstabilityCriticalThreshold,
        int InstabilityCollapseThreshold,

        // Size & mass
        double MaxPartScaleMultiplier,
        double MaxItemExtentTiles,
        double MaxItemMass,

        // Quality
        int MQMin,
        int MQMax,
        int AQMin,
        int AQMax,

        // Quality-derived caps
        double MaxStrengthMultiplierFromMQ,
        double MaxDurabilityMultiplierFromMQ,
        double MaxConductivityMultiplierFromMQ,
        double MaxDensityReductionFromMQ,
        double MaxAnchorToleranceMultiplierFromAQ,
        double MaxHandlingDemandReductionFromAQ,
        double MaxReinforcementDrainReductionFromAQ,
        double MaxEdgePrecisionBonusFromAQ,

        // Effects caps
        int MaxSimultaneousStatusEffectsFromItem,
        int MaxStacksPerEffectType,
        double MaxTotalDamageMultiplierFromEffects,
        double MaxOnHitLifeforceRestoreFraction,

        // Handling safety
        double MinHandlingRatioToInitiateAttack,

        // Reinforcement cost scaling
        double ReinforcementLifeforceCostPerStress,

        // Cascade safety
        int MaxDetachCascadeIterations,

        // Stress safety
        double MaxStress
    );
}
