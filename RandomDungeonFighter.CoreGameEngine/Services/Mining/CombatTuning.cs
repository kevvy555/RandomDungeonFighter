namespace RandomDungeonFighter.CoreGameEngine.Services.Mining
{
    /// <summary>
    /// Centralised tuning constants for the combat system.
    /// All numeric knobs from the stamina, durability, and stress economies live here
    /// so they can be adjusted in one place without touching service code.
    /// </summary>
    public sealed record CombatTuning
    {
        // ── Stamina Economy (7.1) ──────────────────────────────────────

        /// <summary>Base stamina cost for a single swing (light tool, no encumbrance).</summary>
        public double BaseStaminaCostPerSwing { get; init; } = 5.5;

        /// <summary>
        /// Minimum stamina cost per swing regardless of weapon weight or modifiers.
        /// Ensures even the lightest tools cause meaningful stamina drain over time.
        /// </summary>
        public double MinStaminaCostPerSwing { get; init; } = 1.0;

        /// <summary>
        /// Multiplier per weapon complexity point: total = 1.0 + complexity × this.
        /// A 10-part weapon with complexity ~10 costs about 2×.
        /// </summary>
        public double ComplexityMultiplierScale { get; init; } = 0.01;

        /// <summary>
        /// Minimum handling ratio used in the cost divisor.
        /// handlingPenalty = 1.0 / max(MinHandlingPenaltyCap, handlingRatio).
        /// At 0.3, poor handling triples cost.
        /// </summary>
        public double MinHandlingPenaltyCap { get; init; } = 0.3;

        /// <summary>
        /// Encumbrance cost scaling factor:
        /// staminaCost *= 1.0 + encumbranceRatio × this.
        /// At 0.5, full load adds 50%.
        /// </summary>
        public double EncumbranceCostScale { get; init; } = 0.5;

        /// <summary>Default stamina regen rate per second (base, before modifiers).</summary>
        public double DefaultStaminaRegenPerSecond { get; init; } = 5.0;

        /// <summary>Default starting maximum stamina for a character.</summary>
        public double DefaultStaminaMax { get; init; } = 100.0;

        // ── Durability Economy (7.2) ───────────────────────────────────

        /// <summary>
        /// Base durability wear fraction per swing on the contact part.
        /// 0.001 = 0.1% per hit ≈ 1000 swings at full durability.
        /// </summary>
        public double BaseWearPerSwing { get; init; } = 0.0001;

        /// <summary>
        /// Vibration falloff per hop in the BFS propagation.
        /// Parts 1 hop away take 30% of contact wear; 2 hops = 9%.
        /// </summary>
        public double VibrationFalloff { get; init; } = 0.3;

        /// <summary>
        /// Instability amplification factor for durability wear.
        /// wear *= 1.0 + (instability / maxInstability) × this.
        /// At 0.5, max instability adds 50% wear.
        /// </summary>
        public double InstabilityWearAmplification { get; init; } = 0.5;

        // ── Mining fracture (ore removal rate) ───────────────────────────

        /// <summary>
        /// Scales material voxel resistance (with density, structural strength, durability).
        /// Raising this slows all mining; lowering speeds it up uniformly across ores.
        /// </summary>
        public double OreResistanceScale { get; init; } = 10.0;

        /// <summary>
        /// Converts weapon damage potential into mining fracture work per swing.
        /// Calibrated so starter small mithril pick at STR 50 yields about 0.5 kg/min on iron ore.
        /// Keep aligned with <see cref="MiningJointDamageScale"/>.
        /// </summary>
        public double MiningDamageScale { get; init; } = 0.00115;

        // ── Joint stress / detachment (7.3) ──────────────────────────────

        /// <summary>
        /// Purpose: How much total joint damage a MAJOR connection can absorb before the child part detaches.
        /// Higher values mean more wall/combat hits before failure; lower values mean faster loosening and drops.
        /// Applied as: capacity = JointCapacityScale * AQnorm * bondStrength * geometry.
        /// Range: Roughly 40-200 for playtesting. Default 80 targets ~75-225 mining hits on iron ore (medium tool, mid AQ, steel+steel).
        /// </summary>
        public double JointCapacityScale { get; init; } = 320.0;

        /// <summary>
        /// Purpose: Minimum assembly-quality factor when computing joint capacity (avg parent/child AQ / AQMax, clamped).
        /// Raises the floor for poorly assembled joints so very low AQ does not collapse capacity toward zero.
        /// Range: 0.05-0.3. Default 0.1 keeps weak assemblies fragile but not instant-fail; 0.2+ forgives low AQ more.
        /// </summary>
        public double MinJointAqNorm { get; init; } = 0.2;

        /// <summary>
        /// Purpose: How much joint damage each mining wall hit adds (after strike energy, intensity, and ore hardness).
        /// Should stay aligned with mining swing damage transfer; lowering slows pick head loosening, raising speeds it up.
        /// Applied as: strikeEnergy = perPartDamagePotential * (Strength/50) * MiningJointDamageScale.
        /// Range: 0.001-0.01. Default matches <see cref="MiningDamageScale"/>; halving roughly doubles hits-to-detach.
        /// </summary>
        public double MiningJointDamageScale { get; init; } = 0.00115;

        /// <summary>
        /// Purpose: How much joint damage each creature melee hit adds (from weapon damage potential and strike intensity).
        /// Controls weapon-on-target stress separately from mining; melee usually needs higher per-hit damage than mining.
        /// Applied as: strikeEnergy = perPartDamagePotential * CombatJointDamageScale (combat mode).
        /// Range: 0.01-0.15. Default 0.05 yields faster joint failure than mining on bone/flesh; above ~0.1 gets very harsh.
        /// </summary>
        public double CombatJointDamageScale { get; init; } = 0.05;

        /// <summary>
        /// Base instability added per mining swing for magic-dependent weapons.
        /// Small value so collapse takes many swings.
        /// </summary>
        public double InstabilityPerSwing { get; init; } = 0.05;

        /// <summary>Instability added per melee hit (strike intensity scaled in pipeline).</summary>
        public double InstabilityPerMeleeHit { get; init; } = 0.05;

        /// <summary>
        /// Creates a <see cref="CombatTuning"/> instance with all default values from
        /// the Phase 7 tuning tables.
        /// </summary>
        public static CombatTuning Default { get; } = new();
    }
}
