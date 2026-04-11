namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 4: Resolves tissue layer penetration depth.
/// Delegates to <see cref="TissueDepthService"/>.
/// </summary>
public sealed class TissueDepthStep : IPipelineStep
{
    private readonly TissueDepthService _tissueDepthService;

    public TissueDepthStep(TissueDepthService tissueDepthService)
    {
        _tissueDepthService = tissueDepthService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        report.PenetrationDepthResult = _tissueDepthService.ResolvePenetration(
            report.HitBodyPart,
            report.WoundSeverityResult,
            context.Damage.WeaponType);
    }
}
