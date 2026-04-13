using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Thin orchestrator — single entry point for all combat resolution.
/// Routes through: pipeline (calculation) -> outcome processor (side effects) -> pool return.
/// Combat only — no fall/poison/environmental damage (use <see cref="EnvironmentalDamageService"/>).
/// </summary>
public sealed class CombatService
{
    private readonly DamagePipelineService _pipeline;
    private readonly CombatOutcomeProcessor _outcomeProcessor;
    private readonly Random _rng;

    /// <summary>
    /// Fired after each combat resolution, before the report is returned to the pool.
    /// Subscribers must snapshot any data they need — the report is recycled immediately after.
    /// Parameters: (DamageReport report, CombatTarget target, CombatSource source).
    /// </summary>
    public event Action<DamageReport, CombatTarget, CombatSource>? CombatResolved;

    public CombatService(
        DamagePipelineService pipeline,
        CombatOutcomeProcessor outcomeProcessor,
        Random? rng = null)
    {
        _pipeline = pipeline;
        _outcomeProcessor = outcomeProcessor;
        _rng = rng ?? new Random();
    }

    /// <summary>
    /// Resolves a single combat hit against a target.
    /// </summary>
    /// <param name="target">The combat target (creature + attack + optional aimed strike).</param>
    /// <param name="source">Who/what is attacking (for attribution and retaliation).</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>Severance report if severance occurred, null otherwise.</returns>
    public SeveranceReport? ResolveCombat(
        CombatTarget target,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        var damage = target.Attack.ToDamagePacket(source.AttackerId);

        // Configure pipeline for aimed strikes
        var config = target.ForcedHitLocation != null
            ? new PipelineStepConfig
            {
                SkipHitLocation = true,
                SkipArmourResolution = false,
                TargetPart = target.ForcedHitLocation
            }
            : PipelineStepConfig.CombatDefault;

        // Run pure calculation pipeline
        var report = _pipeline.ResolveDamage(target.Target, damage, config, _rng);

        // Apply all side effects
        var severanceReport = _outcomeProcessor.ProcessOutcome(
            target.Target, report, source, speciesDefinition);

        // Notify subscribers before the report is recycled
        CombatResolved?.Invoke(report, target, source);

        // Return report to pool
        _pipeline.ReturnReport(report);

        return severanceReport;
    }

    /// <summary>
    /// Resolves combat for multiple targets (AoE, multi-attack).
    /// Consolidates UI events across all targets in the batch.
    /// </summary>
    /// <param name="targets">All combat targets in this batch.</param>
    /// <param name="source">Who/what is attacking.</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>All severance reports from the batch.</returns>
    public List<SeveranceReport> ResolveCombatBatch(
        List<CombatTarget> targets,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        var allSeveranceReports = new List<SeveranceReport>();

        // Group targets by creature for batch processing
        var targetsByCreature = new Dictionary<Physical.CreatureEntity, List<DamageReport>>();

        foreach (var target in targets)
        {
            var damage = target.Attack.ToDamagePacket(source.AttackerId);

            var config = target.ForcedHitLocation != null
                ? new PipelineStepConfig
                {
                    SkipHitLocation = true,
                    SkipArmourResolution = false,
                    TargetPart = target.ForcedHitLocation
                }
                : PipelineStepConfig.CombatDefault;

            var report = _pipeline.ResolveDamage(target.Target, damage, config, _rng);

            if (!targetsByCreature.TryGetValue(target.Target, out var reports))
            {
                reports = new List<DamageReport>();
                targetsByCreature[target.Target] = reports;
            }

            reports.Add(report);
        }

        // Process batch per creature (consolidates UI events)
        foreach (var (creature, reports) in targetsByCreature)
        {
            var severanceReports = _outcomeProcessor.ProcessBatch(
                creature, reports, source, speciesDefinition);

            allSeveranceReports.AddRange(severanceReports);

            // Notify subscribers before reports are recycled
            foreach (var report in reports)
                CombatResolved?.Invoke(report, new CombatTarget { Target = creature }, source);

            // Return all reports to pool
            foreach (var report in reports)
                _pipeline.ReturnReport(report);
        }

        return allSeveranceReports;
    }
}
