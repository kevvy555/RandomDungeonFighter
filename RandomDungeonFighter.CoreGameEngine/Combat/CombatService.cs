using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Thin orchestrator — single entry point for all combat resolution.
/// Routes through: pipeline (calculation) -> outcome processor (side effects) -> weapon impact.
/// </summary>
public sealed class CombatService
{
    private readonly DamagePipelineService _pipeline;
    private readonly CombatOutcomeProcessor _outcomeProcessor;
    private readonly Random _rng;
    private readonly WeaponImpactPipeline? _weaponImpactPipeline;
    private readonly IDefinitionStore? _defs;
    private readonly ItemStorageService? _itemStorage;

    public event Action<CombatHitOutcome, CombatTarget, CombatSource>? CombatResolved;

    public CombatService(
        DamagePipelineService pipeline,
        CombatOutcomeProcessor outcomeProcessor,
        Random? rng = null,
        WeaponImpactPipeline? weaponImpactPipeline = null,
        IDefinitionStore? defs = null,
        ItemStorageService? itemStorage = null)
    {
        _pipeline = pipeline;
        _outcomeProcessor = outcomeProcessor;
        _rng = rng ?? new Random();
        _weaponImpactPipeline = weaponImpactPipeline;
        _defs = defs;
        _itemStorage = itemStorage;
    }

    public CombatHitOutcome ResolveCombat(
        CombatTarget target,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null,
        EntityId? attackerWeaponId = null,
        EntityId? contactPartId = null,
        ICreatureStats? weaponWielder = null)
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

        var severanceReport = _outcomeProcessor.ProcessOutcome(
            target.Target, report, source, speciesDefinition);

        var wearResult = ApplyWeaponImpact(
            attackerWeaponId, contactPartId, weaponWielder, target);

        var outcome = CombatHitOutcome.From(report, damage, severanceReport, wearResult);
        CombatResolved?.Invoke(outcome, target, source);

        _pipeline.ReturnReport(report);
        return outcome;
    }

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

        var outcomes = new CombatHitOutcome[targets.Count];
        for (var i = 0; i < targets.Count; i++)
        {
            var ct = targets[i];
            var packet = ct.Attack.ToDamagePacket(source.AttackerId);
            var config = ct.ForcedHitLocation != null
                ? new PipelineStepConfig
                {
                    SkipHitLocation = true,
                    SkipArmourResolution = false,
                    TargetPart = ct.ForcedHitLocation
                }
                : PipelineStepConfig.CombatDefault;

            var report = _pipeline.ResolveDamage(ct.Target, packet, config, _rng);
            var sev = _outcomeProcessor.ProcessOutcome(
                ct.Target, report, source, speciesDefinition);
            var outcome = CombatHitOutcome.From(report, packet, sev);
            outcomes[i] = outcome;
            CombatResolved?.Invoke(outcome, ct, source);
            _pipeline.ReturnReport(report);
        }

        return new CombatBatchOutcome { Hits = outcomes };
    }

    private DurabilityWearResult? ApplyWeaponImpact(
        EntityId? weaponId,
        EntityId? contactPartId,
        ICreatureStats? wielder,
        CombatTarget target)
    {
        if (_defs is null || _itemStorage is null || !weaponId.HasValue || !contactPartId.HasValue)
            return null;

        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null)
            return null;

        var targetHardness = target.Target.SurfaceHardness;
        var strikeIntensity = target.Attack.StrikeIntensity;

        if (_weaponImpactPipeline is not null && wielder is not null)
        {
            var impactResult = _weaponImpactPipeline.Apply(
                new WeaponImpactRequest(
                    weapon,
                    wielder,
                    contactPartId.Value,
                    strikeIntensity,
                    targetHardness,
                    WeaponImpactMode.Melee,
                    Environment.TickCount64,
                    RunMagicPassiveTick: false),
                _defs);

            _itemStorage.StoreItem(impactResult.Weapon);
            return impactResult.WearResult;
        }

        return null;
    }
}
