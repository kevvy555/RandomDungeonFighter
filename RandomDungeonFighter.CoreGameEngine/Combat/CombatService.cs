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
    /// Fired after each combat resolution, after the <see cref="CombatHitOutcome"/> is built
    /// and before the pooled <see cref="DamageReport"/> is returned.
    /// </summary>
    public event Action<CombatHitOutcome, CombatTarget, CombatSource>? CombatResolved;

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
    /// <returns>Immutable hit outcome; <see cref="CombatHitOutcome.Severance"/> set when severance ran.</returns>
    public CombatHitOutcome ResolveCombat(
        CombatTarget target,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null,
        EntityId? attackerWeaponId = null,
        EntityId? contactPartId = null)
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

        var outcome = CombatHitOutcome.From(report, damage, severanceReport);
        CombatResolved?.Invoke(outcome, target, source);

        _pipeline.ReturnReport(report);
        return outcome;
    }

    /// <summary>
    /// Resolves combat for multiple targets (AoE, multi-attack).
    /// Outcomes are returned in the same order as <paramref name="targets"/>.
    /// </summary>
    /// <param name="targets">All combat targets in this batch.</param>
    /// <param name="source">Who/what is attacking.</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    public CombatBatchOutcome ResolveCombatBatch(
        List<CombatTarget> targets,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        if (targets.Count == 0)
        {
            return new CombatBatchOutcome
            {
                Hits = Array.Empty<CombatHitOutcome>()
            };
        }

        var work = new List<(CombatTarget Target, DamagePacket Packet, DamageReport Report)>(targets.Count);
        foreach (var t in targets)
        {
            var packet = t.Attack.ToDamagePacket(source.AttackerId);
            var config = t.ForcedHitLocation != null
                ? new PipelineStepConfig
                {
                    SkipHitLocation = true,
                    SkipArmourResolution = false,
                    TargetPart = t.ForcedHitLocation
                }
                : PipelineStepConfig.CombatDefault;

            var report = _pipeline.ResolveDamage(t.Target, packet, config, _rng);
            work.Add((t, packet, report));
        }

        var outcomes = new CombatHitOutcome[work.Count];
        var byCreature = new Dictionary<Physical.CreatureEntity, List<int>>();
        for (var i = 0; i < work.Count; i++)
        {
            var creature = work[i].Target.Target;
            if (!byCreature.TryGetValue(creature, out var idxList))
            {
                idxList = new List<int>();
                byCreature[creature] = idxList;
            }
            idxList.Add(i);
        }

        foreach (var (creature, indices) in byCreature)
        {
            foreach (var i in indices)
            {
                var (ct, packet, report) = work[i];
                var sev = _outcomeProcessor.ProcessOutcome(
                    creature, report, source, speciesDefinition);
                var outcome = CombatHitOutcome.From(report, packet, sev);
                outcomes[i] = outcome;
                CombatResolved?.Invoke(outcome, ct, source);
                _pipeline.ReturnReport(report);
            }
        }

        return new CombatBatchOutcome { Hits = outcomes };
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

        _durabilityService.ApplyWear(weapon, request, _defs);
    }
}
