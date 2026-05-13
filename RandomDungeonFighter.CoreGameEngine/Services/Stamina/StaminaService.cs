using System;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Services.Stamina
{
    /// <summary>
    /// Zone-based stamina resource service.
    /// <para>
    /// Regen uses an exponential approach — fast when stamina is empty, tapering as it fills.
    /// <see cref="StaminaRegenPerSecond"/> on the creature is the peak rate at 0% stamina.
    /// Default of 30 recovers ~63% of a 1000-pool in ~33 seconds of rest.
    /// </para>
    /// <para>
    /// Sustained over-exertion in the <see cref="StaminaZone.Spent"/> zone accumulates
    /// <see cref="ICreatureStats.ExhaustionDebt"/>, which reduces the regen rate until it decays.
    /// </para>
    /// </summary>
    public sealed class StaminaService : IStaminaService
    {
        // ── Zone thresholds (stamina ratio) ──────────────────────────
        private const double FreshThreshold    = 0.60;
        private const double WindedThreshold   = 0.30;
        private const double SpentThreshold    = 0.10;

        // ── Regen tuning ─────────────────────────────────────────────
        /// <summary>
        /// Fraction of max stamina added to ExhaustionDebt per unit drained in the Spent zone.
        /// </summary>
        private const double DebtAccumulationRate = 0.50;

        /// <summary>
        /// Fixed amount of ExhaustionDebt decayed per second during regen.
        /// At 50 per second, a full 1000-unit debt clears in 20 seconds of rest.
        /// </summary>
        private const double DebtDecayPerSecond = 50.0;

        /// <summary>
        /// Second Wind restores this fraction of StaminaMax in a single burst.
        /// </summary>
        private const double SecondWindRecoveryFraction = 0.20;

        // ── IStaminaService ──────────────────────────────────────────

        public StaminaDrainResult Drain(ICreatureStats character, double amount)
        {
            amount = Math.Max(0.0, amount);
            var zone = GetZone(character);

            var before = character.StaminaCurrent;
            var drained = Math.Min(before, amount);
            var after = before - drained;

            character.StaminaCurrent = after;

            // Accumulate exhaustion debt when draining while already Spent
            if (zone == StaminaZone.Spent && drained > 0.0)
            {
                character.ExhaustionDebt = Math.Min(
                    character.StaminaMax,
                    character.ExhaustionDebt + drained * DebtAccumulationRate);
            }

            return new StaminaDrainResult(
                Drained: drained,
                Remaining: after,
                Exhausted: after <= 0.0,
                Zone: GetZone(character));
        }

        public StaminaRegenResult Regenerate(ICreatureStats character, double deltaSeconds)
        {
            deltaSeconds = Math.Max(0.0, deltaSeconds);
            if (deltaSeconds == 0.0)
                return new StaminaRegenResult(0.0, character.StaminaCurrent);

            var before = character.StaminaCurrent;

            // Exponential approach: regen proportional to current deficit
            var deficit = character.StaminaMax - before;
            var baseRegen = character.StaminaRegenPerSecond
                * (character.StaminaMax > 0.0 ? deficit / character.StaminaMax : 0.0)
                * deltaSeconds;

            // Encumbrance slows regen — same curve family as <see cref="Items.Derived.DerivedStatsService.ComputeEncumbrance"/>
            // (stamina regen multiplier ~ 1 / (1 + carry ratio), floored for playability).
            var encumbranceRatio = character.MaxCarryMass > 0.0
                ? character.CurrentCarryMass / character.MaxCarryMass
                : 0.0;
            var encumbranceMult = Math.Max(0.10, 1.0 / (1.0 + encumbranceRatio));

            // ExhaustionDebt reduces regen by up to 50%
            var debtPenalty = character.StaminaMax > 0.0
                ? Math.Min(0.5, character.ExhaustionDebt / character.StaminaMax)
                : 0.0;
            var debtMult = 1.0 - debtPenalty;

            var regen = Math.Max(0.0, baseRegen * encumbranceMult * debtMult);
            var after = Math.Min(character.StaminaMax, before + regen);
            character.StaminaCurrent = after;

            // Decay exhaustion debt during rest
            character.ExhaustionDebt = Math.Max(0.0, character.ExhaustionDebt - DebtDecayPerSecond * deltaSeconds);

            // Reset Second Wind eligibility when fully recovered
            if (after >= character.StaminaMax)
                character.SecondWindUsed = false;

            return new StaminaRegenResult(
                Regenerated: after - before,
                Current: after);
        }

        public bool CanAfford(ICreatureStats character, double amount)
        {
            return character.StaminaCurrent >= Math.Max(0.0, amount);
        }

        public StaminaZone GetZone(ICreatureStats character)
        {
            if (character.StaminaMax <= 0.0)
                return StaminaZone.Spent;

            var ratio = character.StaminaCurrent / character.StaminaMax;

            if (ratio > FreshThreshold)   return StaminaZone.Fresh;
            if (ratio > WindedThreshold)  return StaminaZone.Winded;
            if (ratio > SpentThreshold)   return StaminaZone.Fatigued;
            return StaminaZone.Spent;
        }

        public double GetDrainMultiplier(StaminaZone zone) => zone switch
        {
            StaminaZone.Fresh    => 1.0,
            StaminaZone.Winded   => 1.0,
            StaminaZone.Fatigued => 1.2,
            StaminaZone.Spent    => 1.5,
            _                    => 1.0
        };

        public double GetActionDamageMultiplier(StaminaZone zone) => zone switch
        {
            StaminaZone.Fresh    => 1.00,
            StaminaZone.Winded   => 0.85,
            StaminaZone.Fatigued => 0.65,
            StaminaZone.Spent    => 0.40,
            _                    => 1.00
        };

        public double GetMoveSpeedMultiplier(StaminaZone zone) => zone switch
        {
            StaminaZone.Fresh    => 1.00,
            StaminaZone.Winded   => 0.90,
            StaminaZone.Fatigued => 0.75,
            StaminaZone.Spent    => 0.60,
            _                    => 1.00
        };

        public bool ApplySecondWind(ICreatureStats character)
        {
            var zone = GetZone(character);
            if (zone != StaminaZone.Fatigued && zone != StaminaZone.Spent)
                return false;
            if (character.SecondWindUsed)
                return false;

            var burst = character.StaminaMax * SecondWindRecoveryFraction;
            character.StaminaCurrent = Math.Min(character.StaminaMax, character.StaminaCurrent + burst);
            character.SecondWindUsed = true;
            return true;
        }
    }
}
