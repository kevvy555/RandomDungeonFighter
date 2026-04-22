using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 9: Calculates bleed rate change from the wound applied by this hit.
/// Reports the delta (change) in bleed rate rather than the cumulative total:
/// <list type="bullet">
///   <item>External part wound delta = post-hit ActiveBleedRate minus pre-hit ActiveBleedRate.</item>
///   <item>Organ destruction bleed = OrganDestroyedBleedRate per organ newly destroyed this hit.</item>
/// </list>
/// </summary>
public sealed class BleedStep : IPipelineStep
{
    // Internal bleed rate added when an organ is destroyed by a hit (per destroyed organ).
    private const double OrganDestroyedBleedRate = 0.02;

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        // Delta bleed from the external body part wound applied by this hit.
        // For random hits we don't have a pre-hit snapshot, so use the total active rate
        // (on a fresh part this equals the delta; on a previously wounded part it overstates
        // but that is acceptable given we cannot cheaply snapshot before HitLocationStep).
        var postHitPartBleedRate = report.HitBodyPart.ActiveBleedRate;
        report.BleedRateChange = postHitPartBleedRate - context.PreHitPartBleedRate;

        // For organ destruction: only add bleed for organs newly destroyed by this hit
        // (i.e. not already at OrganHealth <= 0 before the hit started).
        foreach (var organ in report.OrgansHit)
        {
            if (!organ.OrganHealth.HasValue || organ.OrganHealth.Value > 0f)
                continue;

            if (!context.PreHitDestroyedOrganIds.Contains(organ.ComponentId.Value))
                report.BleedRateChange += OrganDestroyedBleedRate;
        }
    }
}
