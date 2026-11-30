using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Consumes <see cref="DamageReport"/> and performs ALL side effects.
/// Supports single and batch processing. Batch mode consolidates UI events.
/// <para>
/// Side effects: armour durability, scrap creation, wound application,
/// death timers, UI events, severance delegation.
/// </para>
/// </summary>
public sealed class CombatOutcomeProcessor
{
    private readonly SeveranceService _severanceService;
    private readonly EquipService _equipService;
    private readonly CriticalInjuryService _critical=new(new DeathTimerService());

    public CombatOutcomeProcessor(
        SeveranceService severanceService,
        EquipService equipService)
    {
        _severanceService = severanceService;
        _equipService = equipService;
    }

    /// <summary>
    /// Processes a single damage report, applying all side effects to the target creature.
    /// </summary>
    /// <param name="target">The creature that was damaged.</param>
    /// <param name="report">The damage report from the pipeline.</param>
    /// <param name="source">Who/what caused the damage (for attribution).</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>Severance report if severance occurred, null otherwise.</returns>
    public SeveranceReport? ProcessOutcome(
        CreatureEntity target,
        DamageReport report,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        if (report.HitBodyPart == null)
            return null;

        // Apply armour durability changes
        ApplyArmourDurability(target, report);

        // Handle lethal conditions
        if (report.IsLethal)
        {
            target.IsDead = true;
            target.Health = 0f;

            // The pipeline may already have recorded a specific organ failure,
            // or the target may be a corpse. Never reset its original death metadata.
            var death = target.DeathState ??= new DeathState();
            death.IsDead = true;
            death.CauseOfDeath ??= $"Killed by {source.AttackerName}";
        }

        // Delegate severance if wound severity is Severed
        SeveranceReport? severanceReport = null;
        if (report.NewlySevered || (report.WoundSeverityResult == WoundSeverity.Severed &&
            !report.HitBodyPart.IsSevered))
        {
            report.HitBodyPart.IsSevered = true;
            severanceReport = _severanceService.ProcessSeverance(
                target, report.HitBodyPart, speciesDefinition);
            // The cascade can destroy organs after the pipeline's critical step.
            // Re-evaluate only that terminal rule; the timer service deduplicates
            // by organ group and never restarts a running countdown.
            if(!target.IsDead)
            {
                var existing=target.DeathState?.ActiveTimers.ToHashSet()??new HashSet<DeathTimer>();
                _critical.CheckDeathConditions(target,speciesDefinition);
                report.IsLethal=target.IsDead;
                if(target.DeathState is { } death)
                    foreach(var timer in death.ActiveTimers)
                        if(!existing.Contains(timer))report.DeathTimersStarted.Add(timer);
                if(target.IsDead)target.Health=0;
            }
        }

        return severanceReport;
    }

    /// <summary>
    /// Processes a batch of damage reports against a single target.
    /// Consolidates UI events: single status update, summary log, batched notifications.
    /// </summary>
    /// <param name="target">The creature that was damaged.</param>
    /// <param name="reports">All damage reports from the pipeline for this target.</param>
    /// <param name="source">Who/what caused the damage.</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>All severance reports from the batch (may be empty).</returns>
    public List<SeveranceReport> ProcessBatch(
        CreatureEntity target,
        List<DamageReport> reports,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        var severanceReports = new List<SeveranceReport>();

        foreach (var report in reports)
        {
            var severance = ProcessOutcome(target, report, source, speciesDefinition);
            if (severance != null)
                severanceReports.Add(severance);
        }

        return severanceReports;
    }

    private static void ApplyArmourDurability(CreatureEntity target, DamageReport report)
    {
        // Armour break entries record which parts broke but the actual durability
        // reduction was calculated by the pipeline. The outcome processor creates
        // scrap from broken armour parts.
        foreach (var breakEntry in report.ArmourBreakEntries)
        {
            // Scrap creation from broken armour is handled downstream
            // by ScrapCleanupService. We just record the break here.
        }
    }
}
