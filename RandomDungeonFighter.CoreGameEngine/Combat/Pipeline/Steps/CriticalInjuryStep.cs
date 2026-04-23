using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 8: Checks for critical injury conditions (instant death, death timers).
/// Delegates to <see cref="CriticalInjuryService"/> to evaluate the creature's
/// full wound state and trigger death or start timers as appropriate.
/// </summary>
public sealed class CriticalInjuryStep : IPipelineStep
{
    private readonly CriticalInjuryService _criticalInjuryService;
    private readonly ISpeciesDefinitionService _speciesDefinitionService;

    public CriticalInjuryStep(
        CriticalInjuryService criticalInjuryService,
        ISpeciesDefinitionService speciesDefinitionService)
    {
        _criticalInjuryService = criticalInjuryService;
        _speciesDefinitionService = speciesDefinitionService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        var speciesDef = _speciesDefinitionService.GetDefinition(context.Target.SpeciesId);
        var outcome = _criticalInjuryService.CheckDeathConditions(context.Target, speciesDef, report);
        report.IsLethal = context.Target.IsDead;

        foreach (var timer in outcome.DeathTimersStarted)
            report.DeathTimersStarted.Add(timer);
    }
}
