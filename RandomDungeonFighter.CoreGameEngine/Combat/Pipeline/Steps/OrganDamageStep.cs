using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 6: Applies damage to organs that were hit.
/// Reduces <see cref="Physical.Components.BodyPartComponent.OrganHealth"/> on struck organs.
/// </summary>
public sealed class OrganDamageStep : IPipelineStep
{
    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.OrgansHit.Count == 0 || report.HitBodyPart is null)
            return;

        var hitPart = report.HitBodyPart;
        var mass = hitPart.Mass;
        var damageRatio = mass > 0.0 ? report.DamageAfterArmour / mass : 0.0;

        // Continuous trauma from how hard the external hit was (same scale as WoundService ratios).
        var depthScalar = (float)System.Math.Clamp(
            (damageRatio - WoundService.ScratchThreshold) /
            (WoundService.BaseSeverThreshold - WoundService.ScratchThreshold),
            0.0,
            1.0);

        float severityScalar = report.WoundSeverityResult switch
        {
            Physical.Components.WoundSeverity.Scratch => 0.1f,
            Physical.Components.WoundSeverity.Cut => 0.3f,
            Physical.Components.WoundSeverity.DeepWound => 0.7f,
            Physical.Components.WoundSeverity.Severed => 1.0f,
            _ => 0.0f
        };

        // Blend bucket with penetration so two different deep hits do not always map to identical organ loss.
        float organDamage = System.Math.Clamp(0.5f * severityScalar + 0.5f * depthScalar, 0.02f, 1.0f);

        foreach (var organ in report.OrgansHit)
        {
            if (organ.OrganHealth == null)
                continue;

            organ.OrganHealth = System.Math.Max(0f, organ.OrganHealth.Value - organDamage);
        }
    }
}
