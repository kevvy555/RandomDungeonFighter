using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Computes stat penalties for a creature based on its current wound state
/// and a data-driven <see cref="InjuryEffectDefinition"/>.
/// <para>
/// This service is purely additive — it reads wound state and produces modifiers.
/// It does NOT apply death conditions or side effects; those are delegated to
/// <see cref="CriticalInjuryService"/>.
/// </para>
/// </summary>
public sealed class InjuryEffectService
{
    /// <summary>
    /// Computes the aggregated stat modifier set for a creature given its current wounds
    /// and the species injury-effect definition.
    /// </summary>
    /// <param name="creature">The creature whose body parts are scanned.</param>
    /// <param name="definition">
    /// The species-specific injury rules. When <see langword="null"/>, returns
    /// <see cref="StatModifierSet.None"/> (no penalties).
    /// </param>
    /// <returns>
    /// A <see cref="StatModifierSet"/> with all accumulated penalties.
    /// </returns>
    public StatModifierSet ComputeEffects(CreatureEntity creature, InjuryEffectDefinition? definition)
    {
        if (definition is null)
            return StatModifierSet.None;

        var modifiers = new StatModifierSet();

        foreach (var rule in definition.Effects)
        {
            ApplyRule(creature, rule, modifiers);
        }

        CheckAllEyesLost(creature, modifiers);

        return modifiers;
    }

    /// <summary>
    /// Resolves the species definition from <paramref name="definitionService"/> then delegates to
    /// <see cref="ComputeEffects(CreatureEntity, InjuryEffectDefinition?)"/>.
    /// </summary>
    public StatModifierSet ComputeEffects(CreatureEntity creature, IInjuryEffectDefinitionService definitionService)
    {
        ArgumentNullException.ThrowIfNull(definitionService);
        var speciesId = string.IsNullOrEmpty(creature.SpeciesId) ? "generic" : creature.SpeciesId;
        return ComputeEffects(creature, definitionService.GetDefinition(speciesId));
    }

    /// <summary>
    /// Produces the individual <see cref="InjuryEffect"/> instances active on a creature.
    /// Useful for populating a damage report or UI display of active debuffs.
    /// </summary>
    /// <param name="creature">The creature whose body parts are scanned.</param>
    /// <param name="definition">The species-specific injury rules.</param>
    /// <returns>Read-only list of active injury effects.</returns>
    public IReadOnlyList<InjuryEffect> ComputeActiveEffects(
        CreatureEntity creature,
        InjuryEffectDefinition? definition)
    {
        if (definition is null)
            return System.Array.Empty<InjuryEffect>();

        var effects = new List<InjuryEffect>();

        foreach (var rule in definition.Effects)
        {
            CollectEffectsForRule(creature, rule, effects);
        }

        return effects;
    }

    // ── Private Helpers ───────────────────────────────────────────────────

    private static void ApplyRule(
        CreatureEntity creature,
        BodyPartInjuryEffect rule,
        StatModifierSet modifiers)
    {
        bool appliedOnce = false;

        foreach (var part in creature.BodyParts)
        {
            if (part.PartType != rule.PartType)
                continue;

            if (part.CurrentWound < rule.MinSeverity)
                continue;

            if (!appliedOnce || rule.Cumulative)
            {
                if (!string.IsNullOrEmpty(rule.AffectedStat))
                    modifiers.ApplyStat(rule.AffectedStat, rule.Multiplier);

                if (!string.IsNullOrEmpty(rule.SpecialEffect))
                {
                    if (!modifiers.SpecialEffects.Contains(rule.SpecialEffect))
                        modifiers.SpecialEffects.Add(rule.SpecialEffect);
                }

                appliedOnce = true;
            }
        }
    }

    private static void CollectEffectsForRule(
        CreatureEntity creature,
        BodyPartInjuryEffect rule,
        List<InjuryEffect> effects)
    {
        bool collectedOnce = false;

        foreach (var part in creature.BodyParts)
        {
            if (part.PartType != rule.PartType)
                continue;

            if (part.CurrentWound < rule.MinSeverity)
                continue;

            if (!collectedOnce || rule.Cumulative)
            {
                effects.Add(new InjuryEffect
                {
                    AffectedStat = rule.AffectedStat,
                    Multiplier = rule.Multiplier,
                    SpecialEffect = rule.SpecialEffect,
                    SourcePartType = part.PartType,
                    TriggeringSeverity = part.CurrentWound
                });

                collectedOnce = true;
            }
        }
    }

    /// <summary>
    /// If every eye body part is severed the creature is effectively blind.
    /// Overrides AccuracyMultiplier to a near-zero value regardless of per-eye rules.
    /// </summary>
    private static void CheckAllEyesLost(CreatureEntity creature, StatModifierSet modifiers)
    {
        int eyeCount = 0;
        int severedEyeCount = 0;

        foreach (var part in creature.BodyParts)
        {
            if (part.PartType != BodyPartType.Eye)
                continue;

            eyeCount++;
            if (part.IsSevered)
                severedEyeCount++;
        }

        if (eyeCount > 0 && eyeCount == severedEyeCount)
        {
            modifiers.AccuracyMultiplier = 0.1;
        }
    }
}
