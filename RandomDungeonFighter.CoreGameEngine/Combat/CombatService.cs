using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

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
    private readonly IDurabilityService? _durabilityService;
    private readonly IDefinitionStore? _defs;
    private readonly ItemStorageService? _itemStorage;

    /// <summary>
    /// Fired after each combat resolution, before the report is returned to the pool.
    /// Subscribers must snapshot any data they need — the report is recycled immediately after.
    /// Parameters: (DamageReport report, CombatTarget target, CombatSource source).
    /// </summary>
    public event Action<DamageReport, CombatTarget, CombatSource>? CombatResolved;

    public CombatService(
        DamagePipelineService pipeline,
        CombatOutcomeProcessor outcomeProcessor,
        Random? rng = null,
        IDurabilityService? durabilityService = null,
        IDefinitionStore? defs = null,
        ItemStorageService? itemStorage = null)
    {
        _pipeline = pipeline;
        _outcomeProcessor = outcomeProcessor;
        _rng = rng ?? new Random();
        _durabilityService = durabilityService;
        _defs = defs;
        _itemStorage = itemStorage;
    }

    /// <summary>
    /// Resolves a single combat hit against a target.
    /// </summary>
    /// <param name="target">The combat target (creature + attack + optional aimed strike).</param>
    /// <param name="source">Who/what is attacking (for attribution and retaliation).</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <param name="attackerWeaponId">
    /// Optional weapon entity ID for post-pipeline durability wear (W12).
    /// When provided with <paramref name="contactPartId"/>, the weapon takes wear
    /// proportional to the target's surface hardness.
    /// </param>
    /// <param name="contactPartId">Contact part on the weapon that struck the target.</param>
    /// <returns>Severance report if severance occurred, null otherwise.</returns>
    public SeveranceReport? ResolveCombat(
        CombatTarget target,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null,
        EntityId? attackerWeaponId = null,
        EntityId? contactPartId = null,
        Action<DamageReport>? observeResult = null)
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

        // W12: Post-pipeline weapon durability wear
        ApplyWeaponWear(attackerWeaponId, contactPartId, target);

        // Notify subscribers before the report is recycled
        observeResult?.Invoke(report);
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

    /// <summary>
    /// Applies weapon durability wear after a combat hit (W12).
    /// Uses the target's <see cref="Physical.CreatureEntity.SurfaceHardness"/> (W14) as the
    /// target hardness, and the attack's <see cref="AttackDefinition.StrikeIntensity"/> as
    /// impact severity.
    /// </summary>
    private void ApplyWeaponWear(
        EntityId? weaponId, EntityId? contactPartId,
        CombatTarget target)
    {
        if (_durabilityService is null || _defs is null || _itemStorage is null)
            return;
        if (!weaponId.HasValue || !contactPartId.HasValue)
            return;

        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null) return;

        // W14: target surface hardness from defender body material StructuralStrength
        var targetHardness = target.Target.SurfaceHardness;

        var request = new DurabilityWearRequest(
            contactPartId.Value,
            target.Attack.StrikeIntensity,
            targetHardness,
            0);

        var result = _durabilityService.ApplyWear(weapon, request, _defs);
        _itemStorage.StoreItem(result.UpdatedItem);
    }
}
