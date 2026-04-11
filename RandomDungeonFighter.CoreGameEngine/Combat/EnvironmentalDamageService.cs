using System;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Placeholder service for environmental damage (fall, poison, lava, drowning).
/// NOT implemented — reserves the concept for future scope.
/// Both methods throw <see cref="NotImplementedException"/>.
/// <para>
/// When implemented, both methods would call <see cref="DamagePipelineService"/>
/// with <see cref="PipelineStepConfig.Environmental(BodyPartComponent)"/>.
/// </para>
/// </summary>
public sealed class EnvironmentalDamageService
{
    /// <summary>
    /// Applies one-shot environmental damage (fall, spike trap, single lava tick).
    /// </summary>
    /// <param name="target">The creature receiving damage.</param>
    /// <param name="damagePacket">The damage to apply.</param>
    /// <param name="targetPart">The body part being damaged.</param>
    /// <param name="source">Environmental source for death attribution.</param>
    /// <exception cref="NotImplementedException">Always thrown — not yet implemented.</exception>
    public void ApplyInstantDamage(
        CreatureEntity target,
        DamagePacket damagePacket,
        BodyPartComponent targetPart,
        EnvironmentalSource source)
    {
        throw new NotImplementedException(
            "EnvironmentalDamageService.ApplyInstantDamage is not yet implemented. " +
            "See Phase 7 plan — placeholder to prevent CombatService scope creep.");
    }

    /// <summary>
    /// Applies sustained environmental damage over time (poison, lava immersion, drowning).
    /// Tick lifecycle deferred.
    /// </summary>
    /// <param name="target">The creature receiving damage.</param>
    /// <param name="damagePacket">The damage to apply per tick.</param>
    /// <param name="targetPart">The body part being damaged.</param>
    /// <param name="source">Environmental source for death attribution.</param>
    /// <param name="tickRateGameSeconds">Game seconds between each damage tick.</param>
    /// <exception cref="NotImplementedException">Always thrown — not yet implemented.</exception>
    public void ApplyOverTimeDamage(
        CreatureEntity target,
        DamagePacket damagePacket,
        BodyPartComponent targetPart,
        EnvironmentalSource source,
        double tickRateGameSeconds)
    {
        throw new NotImplementedException(
            "EnvironmentalDamageService.ApplyOverTimeDamage is not yet implemented. " +
            "Tick lifecycle deferred. See Phase 7 plan.");
    }
}
