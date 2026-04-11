using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 1: Selects which body part is hit.
/// Delegates to <see cref="HitLocationService"/>.
/// Skipped when <see cref="PipelineStepConfig.SkipHitLocation"/> is true.
/// </summary>
public sealed class HitLocationStep : IPipelineStep
{
    private readonly HitLocationService _hitLocationService;

    public HitLocationStep(HitLocationService hitLocationService)
    {
        _hitLocationService = hitLocationService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (context.Config.SkipHitLocation)
        {
            report.HitBodyPart = context.Config.TargetPart;
            return;
        }

        report.HitBodyPart = _hitLocationService.SelectHitTarget(
            context.Target,
            HitZone.Random,
            context.Rng);
    }
}
