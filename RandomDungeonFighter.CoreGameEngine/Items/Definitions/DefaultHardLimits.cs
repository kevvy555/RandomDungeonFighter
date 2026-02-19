namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Convenience baseline limits for early development.
    /// You can replace this with your own tuned HardLimitsDef in your DefinitionStore.
    /// </summary>
    public static class DefaultHardLimits
    {
        public static HardLimitsDef Create() => new HardLimitsDef(
            // Structural graph caps
            MaxTotalParts: 128,
            MaxStructuralParts: 64,
            MaxFinishingParts: 64,
            MaxAugmentParts: 256,
            MaxMajorLinks: 128,
            MaxMajorDepth: 32,
            MaxCycles: 16,
            MaxMultiFinishingPerMajorAnchor: 8,

            // Augments
            MaxAugmentsPerHostPart: 16,
            MaxAugmentNestingDepth: 8,
            MaxTotalAugments: 256,

            // Magic
            MaxActiveAmplifiers: 16,
            MaxReinforcementMultiplierPerJoint: 5.0,
            MaxPassiveDrainFractionPerMinute: 0.25,
            InstabilityMax: 1000,
            InstabilityCriticalThreshold: 700,
            InstabilityCollapseThreshold: 900,

            // Size & mass
            MaxPartScaleMultiplier: 20.0,
            MaxItemExtentTiles: 64.0,
            MaxItemMass: 5000.0,

            // Quality
            MQMin: 1,
            MQMax: 1000,
            AQMin: 1,
            AQMax: 1000,

            // Quality-derived caps
            MaxStrengthMultiplierFromMQ: 2.0,
            MaxDurabilityMultiplierFromMQ: 2.0,
            MaxConductivityMultiplierFromMQ: 2.0,
            MaxDensityReductionFromMQ: 0.25,
            MaxAnchorToleranceMultiplierFromAQ: 2.0,
            MaxHandlingDemandReductionFromAQ: 0.35,
            MaxReinforcementDrainReductionFromAQ: 0.35,
            MaxEdgePrecisionBonusFromAQ: 0.35,

            // Effects caps
            MaxSimultaneousStatusEffectsFromItem: 8,
            MaxStacksPerEffectType: 8,
            MaxTotalDamageMultiplierFromEffects: 2.0,
            MaxOnHitLifeforceRestoreFraction: 0.05,

            // Handling safety
            MinHandlingRatioToInitiateAttack: 0.05,

            // Reinforcement cost scaling
            ReinforcementLifeforceCostPerStress: 0.0025,

            // Cascade safety
            MaxDetachCascadeIterations: 32,

            // Stress safety
            MaxStress: 1_000_000.0
        );
    }
}
