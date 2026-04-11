using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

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
        DamageReportPool pool)
    {
        _pool = pool;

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

        var context = new PipelineContext
        {
            Target = target,
            Damage = damage,
            Config = config,
            Rng = rng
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
}
