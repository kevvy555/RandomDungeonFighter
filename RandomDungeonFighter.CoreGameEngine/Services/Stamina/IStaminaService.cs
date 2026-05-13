using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Services.Stamina
{
    /// <summary>
    /// Result of a stamina drain operation.
    /// </summary>
    public sealed record StaminaDrainResult(
        double Drained,
        double Remaining,
        bool Exhausted,
        StaminaZone Zone);

    /// <summary>
    /// Result of a stamina regeneration tick.
    /// </summary>
    public sealed record StaminaRegenResult(
        double Regenerated,
        double Current);

    public interface IStaminaService
    {
        // ── Core operations ─────────────────────────────────────────
        StaminaDrainResult Drain(ICreatureStats character, double amount);
        StaminaRegenResult Regenerate(ICreatureStats character, double deltaSeconds);
        bool CanAfford(ICreatureStats character, double amount);

        // ── Zone query ──────────────────────────────────────────────
        /// <summary>Returns the current fatigue zone for <paramref name="character"/>.</summary>
        StaminaZone GetZone(ICreatureStats character);

        // ── Zone-based multipliers ──────────────────────────────────
        /// <summary>
        /// Cost multiplier applied to stamina drain in the given zone.
        /// Actions cost more when the creature is already fatigued.
        /// </summary>
        double GetDrainMultiplier(StaminaZone zone);

        /// <summary>
        /// Damage output multiplier for physical actions in the given zone.
        /// Tired creatures hit with less force.
        /// </summary>
        double GetActionDamageMultiplier(StaminaZone zone);

        /// <summary>
        /// Movement speed multiplier for the given zone.
        /// Tired creatures move more slowly.
        /// </summary>
        double GetMoveSpeedMultiplier(StaminaZone zone);

        // ── Second Wind ─────────────────────────────────────────────
        /// <summary>
        /// Applies a one-time burst recovery of 20% of max stamina when the creature
        /// is in the Fatigued or Spent zone and has not yet used Second Wind this cycle.
        /// Returns true if the burst was applied.
        /// </summary>
        bool ApplySecondWind(ICreatureStats character);
    }
}
