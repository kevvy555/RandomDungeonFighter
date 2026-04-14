using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 7: Computes injury effects triggered by the creature's current wound state.
/// Delegates to <see cref="InjuryEffectService"/> and populates
/// <see cref="DamageReport.InjuryEffectsTriggered"/> with only the effects that are
/// <em>newly active</em> after this hit — i.e. not present before the wound was applied.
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
        var postHitEffects = _injuryEffectService.ComputeActiveEffects(context.Target, definition);

        foreach (var effect in postHitEffects)
        {
            if (!context.PreHitEffectKeys.Contains(BuildEffectKey(effect)))
                report.InjuryEffectsTriggered.Add(effect);
        }
    }

    /// <summary>
    /// Builds a stable string key that uniquely identifies an injury effect entry.
    /// Used to diff pre-hit vs post-hit active effects.
    /// </summary>
    public static string BuildEffectKey(InjuryEffect effect) =>
        $"{effect.SourcePartType}:{effect.TriggeringSeverity}:{effect.AffectedStat}:{effect.SpecialEffect}";
}
