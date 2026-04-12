using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 3: Applies wound severity based on damage after armour.
/// Delegates to <see cref="WoundService"/>.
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

        var result = _woundService.ApplyWound(report.HitBodyPart, report.DamageAfterArmour);
        report.WoundSeverityResult = result.NewSeverity;

        // Track whether this wound was caused by blunt damage.
        // Blunt wounds below Severed produce no blood loss (bruising, not open wounds).
        if (context.Damage.WeaponType == WeaponType.Blunt)
            report.HitBodyPart.IsBluntWound = true;
    }
}
