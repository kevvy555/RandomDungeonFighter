namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 6: Applies damage to organs that were hit.
/// Reduces <see cref="Physical.Components.BodyPartComponent.OrganHealth"/> on struck organs.
/// </summary>
public sealed class OrganDamageStep : IPipelineStep
{
    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.OrgansHit.Count == 0)
            return;

        foreach (var organ in report.OrgansHit)
        {
            if (organ.OrganHealth == null)
                continue;

            // Damage proportional to wound severity
            float organDamage = report.WoundSeverityResult switch
            {
                Physical.Components.WoundSeverity.Scratch => 0.1f,
                Physical.Components.WoundSeverity.Cut => 0.3f,
                Physical.Components.WoundSeverity.DeepWound => 0.7f,
                Physical.Components.WoundSeverity.Severed => 1.0f,
                _ => 0.0f
            };

            organ.OrganHealth = System.Math.Max(0f, organ.OrganHealth.Value - organDamage);
        }
    }
}
