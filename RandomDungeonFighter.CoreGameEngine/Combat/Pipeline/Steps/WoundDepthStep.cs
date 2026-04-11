namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 5: Determines whether the wound reaches an organ.
/// Delegates to <see cref="WoundDepthService"/>.
/// </summary>
public sealed class WoundDepthStep : IPipelineStep
{
    private readonly WoundDepthService _woundDepthService;

    public WoundDepthStep(WoundDepthService woundDepthService)
    {
        _woundDepthService = woundDepthService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        var organ = _woundDepthService.RollOrganHit(
            report.HitBodyPart,
            report.PenetrationDepthResult,
            context.Damage.WeaponType,
            context.Target.BodyParts,
            context.Rng);

        if (organ != null)
            report.OrgansHit.Add(organ);
    }
}
