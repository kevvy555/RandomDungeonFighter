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
/// Authoritative fatality data is read only from <see cref="SpeciesDefinition.Organs"/>
/// (<see cref="OrganDefinition"/>): non-viable organ thresholds, instant vs timed death,
/// and survival windows. Injury JSON must not duplicate these values.
/// </para>
/// <para>
/// Fatal conditions checked (in priority order):
/// <list type="number">
///   <item>Head severed — instant death.</item>
///   <item>Each vital organ group non-viable — instant if
///         <see cref="OrganDefinition.DeathTimerSeconds"/> is null, otherwise a
///         <see cref="DeathTimer"/> for that species-defined duration.</item>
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
    /// kills it immediately or starts <see cref="DeathTimer"/> instances via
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
    /// <see cref="SeveranceService"/> commits <see cref="BodyPartComponent.IsSevered"/>.
    /// </param>
    /// <returns>Timers started by this call only (never pre-existing active timers).</returns>
    public CriticalInjuryResult CheckDeathConditions(
        CreatureEntity creature,
        SpeciesDefinition? speciesDef,
        DamageReport? triggerHit = null)
    {
        var timersStarted = new List<DeathTimer>();

        if (creature.IsDead)
            return new CriticalInjuryResult { DeathTimersStarted = timersStarted };

        if (IsHeadSevered(creature, triggerHit))
        {
            KillInstant(creature, "Head severed");
            return new CriticalInjuryResult { DeathTimersStarted = timersStarted };
        }

        EvaluateVitalOrgans(creature, speciesDef, timersStarted);

        return new CriticalInjuryResult { DeathTimersStarted = timersStarted };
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

    private void EvaluateVitalOrgans(
        CreatureEntity creature,
        SpeciesDefinition? speciesDef,
        List<DeathTimer> timersStarted)
    {
        if (speciesDef?.Organs is null)
            return;

        foreach (var organDef in speciesDef.Organs)
        {
            if (!organDef.IsVital)
                continue;

            if (!IsOrganGroupNonViable(creature, organDef))
                continue;

            if (TryTriggerOrganFatality(creature, organDef, timersStarted) && creature.IsDead)
                return;
        }
    }

    /// <summary>
    /// Returns true when ALL organs of the given type are non-viable per
    /// <see cref="OrganDefinition.FailureOrganHealthMax"/> / destroyed rules.
    /// </summary>
    private static bool IsOrganGroupNonViable(CreatureEntity creature, OrganDefinition organDef)
    {
        string organTypeStr = organDef.OrganType.ToString();

        int total = 0;
        int nonViable = 0;

        foreach (var part in creature.BodyParts)
        {
            if (!string.Equals(part.OrganType, organTypeStr, StringComparison.OrdinalIgnoreCase))
                continue;

            total++;
            if (VitalOrganFatality.IsOrganNonViable(part.OrganHealth, organDef))
                nonViable++;
        }

        return total > 0 && total == nonViable;
    }

    /// <summary>
    /// Applies fatality for a non-viable organ group. Returns true if the creature is dead after this call.
    /// </summary>
    private bool TryTriggerOrganFatality(
        CreatureEntity creature,
        OrganDefinition organDef,
        List<DeathTimer> timersStarted)
    {
        string organTypeStr = organDef.OrganType.ToString();
        string cause = $"{organTypeStr} failure";

        if (organDef.DeathTimerSeconds is null)
        {
            KillInstant(creature, cause);
            return true;
        }

        var timer = new DeathTimer
        {
            OrganType = organTypeStr,
            Cause = cause,
            RemainingGameSeconds = organDef.DeathTimerSeconds.Value
        };

        _deathTimerService.AddTimer(creature, timer);
        timersStarted.Add(timer);

        if (timer.IsExpired)
        {
            KillInstant(creature, cause);
            return true;
        }

        return false;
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
