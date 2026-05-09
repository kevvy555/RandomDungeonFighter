using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Orchestrates the 9-step damage pipeline as a pure calculation service.
/// Returns a <see cref="DamageReport"/> with zero side effects.
/// Single-threaded. Reads live creature state directly (no pre-snapshot).
/// <para>
/// Pipeline steps: HitLocation -> ArmourResolution -> Wound -> TissueDepth ->
/// WoundDepth -> OrganDamage -> InjuryEffect -> CriticalInjury -> Bleed
/// </para>
/// </summary>
public sealed class DamagePipelineService
{
    private readonly IReadOnlyList<IPipelineStep> _steps;
    private readonly DamageReportPool _pool;
    private readonly ItemStorageService? _itemStorage;
    private readonly InjuryEffectService _injuryEffectService;
    private readonly IInjuryEffectDefinitionService _injuryEffectDefinitionService;

    /// <summary>
    /// Creates a new pipeline service with the standard 9-step sequence.
    /// </summary>
    public DamagePipelineService(
        HitLocationService hitLocationService,
        WoundService woundService,
        InjuryEffectService injuryEffectService,
        IInjuryEffectDefinitionService injuryEffectDefinitionService,
        CriticalInjuryService criticalInjuryService,
        ISpeciesDefinitionService speciesDefinitionService,
        DamageReportPool pool,
        ItemStorageService? itemStorage = null)
    {
        _pool = pool;
        _itemStorage = itemStorage;
        _injuryEffectService = injuryEffectService;
        _injuryEffectDefinitionService = injuryEffectDefinitionService;

        var armourResolution = new ArmourResolutionService();
        var tissueDepth = new TissueDepthService();
        var woundDepth = new WoundDepthService();

        _steps = new IPipelineStep[]
        {
            new HitLocationStep(hitLocationService),
            new ArmourResolutionStep(armourResolution),
            new WoundStep(woundService),
            new TissueDepthStep(tissueDepth),
            new WoundDepthStep(woundDepth),
            new OrganDamageStep(),
            new InjuryEffectStep(injuryEffectService, injuryEffectDefinitionService),
            new CriticalInjuryStep(criticalInjuryService, speciesDefinitionService),
            new BleedStep()
        };
    }

    /// <summary>
    /// Resolves a single damage application through the 9-step pipeline.
    /// Returns a pooled <see cref="DamageReport"/> — caller must return it to the pool
    /// via <see cref="DamageReportPool.Return"/> after consuming results.
    /// </summary>
    /// <param name="target">The creature being attacked.</param>
    /// <param name="damage">The incoming damage packet.</param>
    /// <param name="config">Pipeline step configuration.</param>
    /// <param name="rng">Random number generator for hit rolls.</param>
    /// <returns>A damage report capturing all pipeline step outcomes.</returns>
    public DamageReport ResolveDamage(
        CreatureEntity target,
        DamagePacket damage,
        PipelineStepConfig config,
        Random rng)
    {
        var report = _pool.Acquire();

        var preHitKeys = BuildPreHitEffectKeys(target);
        var preHitDestroyedOrganIds = BuildPreHitDestroyedOrganIds(target);
        var preHitPartBleedRate = BuildPreHitPartBleedRate(target, config);

        var context = new PipelineContext
        {
            Target = target,
            Damage = damage,
            Config = config,
            Rng = rng,
            ItemStorage = _itemStorage,
            PreHitEffectKeys = preHitKeys,
            PreHitDestroyedOrganIds = preHitDestroyedOrganIds,
            PreHitPartBleedRate = preHitPartBleedRate
        };

        foreach (var step in _steps)
        {
            step.Execute(context, report);
        }

        return report;
    }

    /// <summary>
    /// Returns a <see cref="DamageReport"/> to the pool after consumption.
    /// </summary>
    public void ReturnReport(DamageReport report)
    {
        _pool.Return(report);
    }

    /// <summary>
    /// Snapshots the injury effect signatures currently active on the target
    /// <em>before</em> this hit's wound is applied, so <see cref="Steps.InjuryEffectStep"/>
    /// can report only the effects that are new after the wound.
    /// </summary>
    private HashSet<string> BuildPreHitEffectKeys(CreatureEntity target)
    {
        var definition = _injuryEffectDefinitionService.GetDefinition(target.SpeciesId);
        var preHitEffects = _injuryEffectService.ComputeActiveEffects(target, definition);
        var keys = new HashSet<string>(preHitEffects.Count);
        foreach (var effect in preHitEffects)
            keys.Add(InjuryEffectStep.BuildEffectKey(effect));
        return keys;
    }

    /// <summary>
    /// Snapshots the ComponentIds of organs that are already destroyed (OrganHealth &lt;= 0)
    /// before this hit, so <see cref="Steps.BleedStep"/> only adds destruction bleed for
    /// organs newly destroyed by this hit.
    /// </summary>
    private static HashSet<System.Guid> BuildPreHitDestroyedOrganIds(CreatureEntity target)
    {
        var ids = new HashSet<System.Guid>();
        foreach (var part in target.BodyParts)
        {
            if (part.OrganHealth.HasValue && part.OrganHealth.Value <= 0f)
                ids.Add(part.ComponentId.Value);
        }
        return ids;
    }

    /// <summary>
    /// Captures the active bleed rate of the part that will be hit, before the wound is applied.
    /// Used by <see cref="Steps.BleedStep"/> to compute a true per-hit bleed delta.
    /// Returns 0 when the hit location cannot be determined pre-pipeline (random hit).
    /// </summary>
    private static double BuildPreHitPartBleedRate(CreatureEntity target, PipelineStepConfig config)
    {
        // Only meaningful when the hit location is forced (aimed strike).
        // For random hits, HitLocationStep runs first so we cannot know which part will be hit.
        if (config.SkipHitLocation && config.TargetPart != null)
            return config.TargetPart.ActiveBleedRate;
        return 0.0;
    }
}
