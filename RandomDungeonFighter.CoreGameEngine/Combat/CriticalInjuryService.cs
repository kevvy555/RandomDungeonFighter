using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Evaluates a creature's current wound and organ state to determine
/// whether fatal conditions have been triggered.
/// <para>
/// Strictly separated from <see cref="Injuries.InjuryEffectService"/>:
/// this service handles death conditions only and never produces stat modifiers.
/// </para>
/// <para>
/// Fatal conditions checked (in priority order):
/// <list type="number">
///   <item>Head severed — instant death.</item>
///   <item>Brain wound is DeepWound or Severed — instant death.</item>
///   <item>Each vital organ destroyed (OrganHealth &lt;= 0) — death timer from
///         <see cref="OrganDefinition.DeathTimerSeconds"/> (null = instant).</item>
/// </list>
/// </para>
/// </summary>
public sealed class CriticalInjuryService
{
    private readonly DeathTimerService _deathTimerService;

    public CriticalInjuryService(DeathTimerService deathTimerService)
    {
        _deathTimerService = deathTimerService;
    }

    /// <summary>
    /// Inspects <paramref name="creature"/> for fatal wound conditions and either
    /// kills it immediately or starts a <see cref="DeathTimer"/> via
    /// <see cref="DeathTimerService"/>.
    /// </summary>
    /// <param name="creature">The creature to evaluate.</param>
    /// <param name="speciesDef">
    /// Species definition providing organ metadata.
    /// When <see langword="null"/>, only structural (body-part) checks are performed.
    /// </param>
    /// <param name="triggerHit">
    /// Optional pipeline report for the current strike. When <see cref="DamageReport.WoundSeverityResult"/>
    /// is <see cref="WoundSeverity.Severed"/> for the head, this is treated as decapitation even before
    /// <see cref="BodyPartComponent.IsSevered"/> is committed in <see cref="SeveranceService"/>.
    /// </param>
    public void CheckDeathConditions(
        CreatureEntity creature,
        SpeciesDefinition? speciesDef,
        DamageReport? triggerHit = null)
    {
        if (creature.IsDead)
            return;

        if (IsHeadSevered(creature, triggerHit))
        {
            KillInstant(creature, "Head severed");
            return;
        }

        if (IsBrainFatallyWounded(creature))
        {
            KillInstant(creature, "Fatal brain injury");
            return;
        }

        CheckVitalOrgans(creature, speciesDef);
    }

    // ── Private Checks ────────────────────────────────────────────────────

    private static bool IsHeadSevered(CreatureEntity creature, DamageReport? triggerHit)
    {
        foreach (var part in creature.BodyParts)
        {
            if (part.PartType == BodyPartType.Head && part.IsSevered)
                return true;
        }

        if (triggerHit?.HitBodyPart is { } hit &&
            hit.PartType == BodyPartType.Head &&
            triggerHit.WoundSeverityResult == WoundSeverity.Severed)
            return true;

        return false;
    }

    private static bool IsBrainFatallyWounded(CreatureEntity creature)
    {
        foreach (var part in creature.BodyParts)
        {
            if (part.PartType != BodyPartType.Brain)
                continue;

            // Fatal if the brain body part itself has a deep wound or is severed
            if (part.CurrentWound >= WoundSeverity.DeepWound)
                return true;

            // Fatal if the brain organ has been destroyed via OrganHealth damage
            // (reached through the containing Head part rather than targeted directly)
            if (part.OrganHealth.HasValue && part.OrganHealth.Value <= 0f)
                return true;
        }
        return false;
    }

    private void CheckVitalOrgans(CreatureEntity creature, SpeciesDefinition? speciesDef)
    {
        if (speciesDef?.Organs is null)
            return;

        foreach (var organDef in speciesDef.Organs)
        {
            if (!organDef.IsVital)
                continue;

            if (IsOrganGroupDestroyed(creature, organDef))
            {
                TriggerOrganDeath(creature, organDef);

                if (creature.IsDead)
                    return;
            }
        }
    }

    /// <summary>
    /// Returns true when ALL organs of the given type are destroyed (OrganHealth &lt;= 0).
    /// A species with two lungs requires both destroyed for the condition to trigger.
    /// </summary>
    private static bool IsOrganGroupDestroyed(CreatureEntity creature, OrganDefinition organDef)
    {
        string organTypeStr = organDef.OrganType.ToString();

        int total = 0;
        int destroyed = 0;

        foreach (var part in creature.BodyParts)
        {
            if (!string.Equals(part.OrganType, organTypeStr, StringComparison.OrdinalIgnoreCase))
                continue;

            total++;
            if (part.OrganHealth.HasValue && part.OrganHealth.Value <= 0f)
                destroyed++;
        }

        return total > 0 && total == destroyed;
    }

    private void TriggerOrganDeath(CreatureEntity creature, OrganDefinition organDef)
    {
        string organTypeStr = organDef.OrganType.ToString();
        string cause = $"{organTypeStr} failure";

        if (organDef.DeathTimerSeconds is null)
        {
            KillInstant(creature, cause);
            return;
        }

        var timer = new DeathTimer
        {
            OrganType = organTypeStr,
            Cause = cause,
            RemainingGameSeconds = organDef.DeathTimerSeconds.Value
        };

        _deathTimerService.AddTimer(creature, timer);

        if (timer.IsExpired)
            KillInstant(creature, cause);
    }

    private static void KillInstant(CreatureEntity creature, string cause)
    {
        creature.IsDead = true;

        var state = creature.DeathState ??= new DeathState();
        state.IsDead = true;
        state.CauseOfDeath = cause;
        state.ActiveTimers.Clear();
    }
}
