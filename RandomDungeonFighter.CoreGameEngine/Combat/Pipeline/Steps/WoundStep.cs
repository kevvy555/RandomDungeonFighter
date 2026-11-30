using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 3: Applies wound severity based on damage after armour.
/// Delegates to <see cref="WoundService"/>. Passes weapon type so the wound service
/// can classify blunt wounds separately and apply weapon-type sever thresholds.
/// </summary>
public sealed class WoundStep : IPipelineStep
{
    private readonly WoundService _woundService;

    public WoundStep(WoundService woundService)
    {
        _woundService = woundService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        var result = _woundService.ApplyWound(
            report.HitBodyPart,
            report.DamageAfterArmour,
            context.Damage.WeaponType);

        report.WoundSeverityResult = result.NewSeverity;
        report.NewlySevered = result.AppliedWoundType == RandomDungeonFighter.CoreGameEngine.Physical.Components.WoundSeverity.Severed;
    }
}
