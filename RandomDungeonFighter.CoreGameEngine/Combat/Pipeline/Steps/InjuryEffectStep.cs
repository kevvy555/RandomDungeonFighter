using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 7: Computes injury effects triggered by the creature's current wound state.
/// Delegates to <see cref="InjuryEffectService"/> and populates
/// <see cref="DamageReport.InjuryEffectsTriggered"/> with active effects.
/// </summary>
public sealed class InjuryEffectStep : IPipelineStep
{
    private readonly InjuryEffectService _injuryEffectService;
    private readonly IInjuryEffectDefinitionService _definitionService;

    public InjuryEffectStep(
        InjuryEffectService injuryEffectService,
        IInjuryEffectDefinitionService definitionService)
    {
        _injuryEffectService = injuryEffectService;
        _definitionService = definitionService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        var definition = _definitionService.GetDefinition(context.Target.SpeciesId);
        var effects = _injuryEffectService.ComputeActiveEffects(context.Target, definition);

        foreach (var effect in effects)
            report.InjuryEffectsTriggered.Add(effect);
    }
}
