using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 9: Calculates bleed rate change from the wound.
/// Uses the existing <see cref="BleedService"/> tick model and
/// <see cref="Physical.Components.BodyPartComponent.ActiveBleedRate"/>.
/// </summary>
public sealed class BleedStep : IPipelineStep
{
    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        // The bleed rate is already encoded on the body part via ActiveBleedRate
        // which is derived from CurrentWound (set by WoundStep).
        // Report the current active bleed rate as the change value.
        report.BleedRateChange = report.HitBodyPart.ActiveBleedRate;
    }
}
