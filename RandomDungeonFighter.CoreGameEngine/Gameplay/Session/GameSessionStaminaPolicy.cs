using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Stamina drain, regen, and Second Wind rules for <see cref="GameSessionController"/>.
/// </summary>
public static class GameSessionStaminaPolicy
{
    public const float RunSpeedMultiplier = 3f;
    public const float WalkStaminaDrain = 6f;
    public const float RunStaminaDrain = 20f;
    public const float MiningStaminaDrain = 3f;
    public const float SecondWindIdleThreshold = 2.5f;
    public const double PlayerMeleeSwingStaminaCost = 10.0;

    /// <summary>
    /// Drains stamina based on movement speed. Encumbrance increases drain.
    /// Resets the Second Wind idle timer.
    /// </summary>
    public static void DrainStaminaForMovement(
        ICreatureStats character,
        IStaminaService staminaService,
        ref float idleStaminaTimer,
        float deltaSeconds,
        float speedMultiplier)
    {
        idleStaminaTimer = 0f;

        var drainRate = speedMultiplier >= RunSpeedMultiplier ? RunStaminaDrain : WalkStaminaDrain;

        var encumbranceRatio = character.MaxCarryMass > 0
            ? character.CurrentCarryMass / character.MaxCarryMass
            : 0.0;
        double encumbranceMultiplier;
        if (speedMultiplier >= RunSpeedMultiplier)
            encumbranceMultiplier = 1.0 + (encumbranceRatio * encumbranceRatio * 3.0);
        else
            encumbranceMultiplier = 1.0 + (encumbranceRatio * encumbranceRatio);

        var drain = drainRate * deltaSeconds * encumbranceMultiplier;
        staminaService.Drain(character, drain);
    }

    /// <summary>
    /// Consumes stamina for a single player melee swing. Resets the Second Wind idle timer.
    /// </summary>
    public static void ConsumeStaminaForPlayerMelee(
        ICreatureStats character,
        IStaminaService staminaService,
        ref float idleStaminaTimer,
        double cost = PlayerMeleeSwingStaminaCost)
    {
        idleStaminaTimer = 0f;
        staminaService.Drain(character, cost);
    }

    /// <summary>
    /// Drains stamina for mining/digging actions. Encumbrance increases drain.
    /// Resets the Second Wind idle timer.
    /// </summary>
    public static void DrainStaminaForMining(
        ICreatureStats character,
        IStaminaService staminaService,
        ref float idleStaminaTimer,
        float deltaSeconds)
    {
        idleStaminaTimer = 0f;

        var encumbranceRatio = character.MaxCarryMass > 0
            ? character.CurrentCarryMass / character.MaxCarryMass
            : 0.0;
        var encumbranceMultiplier = 1.0 + (encumbranceRatio * 0.5);

        var drain = MiningStaminaDrain * deltaSeconds * encumbranceMultiplier;
        staminaService.Drain(character, drain);
    }

    /// <summary>
    /// Delegates stamina and lifeforce regeneration to their respective services.
    /// </summary>
    public static void RegenStamina(
        CreatureEntity character,
        IStaminaService staminaService,
        float deltaSeconds)
    {
        staminaService.Regenerate(character, deltaSeconds);
        character.RegenerateLifeforceFromEssence(deltaSeconds);
    }

    /// <summary>
    /// Fires Second Wind if the player has been idle long enough and is in Fatigued or Spent zone.
    /// Resets the idle timer after a successful burst.
    /// </summary>
    public static void TryApplySecondWind(
        ICreatureStats character,
        IStaminaService staminaService,
        ref float idleStaminaTimer,
        float idleTimerSeconds)
    {
        if (idleTimerSeconds < SecondWindIdleThreshold)
            return;

        if (staminaService.ApplySecondWind(character))
            idleStaminaTimer = 0f;
    }
}
