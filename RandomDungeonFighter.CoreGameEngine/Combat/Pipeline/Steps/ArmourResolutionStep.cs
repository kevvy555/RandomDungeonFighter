using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 2: Resolves armour protection at the hit location.
/// Delegates to <see cref="ArmourResolutionService"/>.
/// Skipped when <see cref="PipelineStepConfig.SkipArmourResolution"/> is true.
/// </summary>
public sealed class ArmourResolutionStep : IPipelineStep
{
    private readonly ArmourResolutionService _armourResolutionService;

    public ArmourResolutionStep(ArmourResolutionService armourResolutionService)
    {
        _armourResolutionService = armourResolutionService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (context.Config.SkipArmourResolution || report.HitBodyPart == null)
        {
            report.DamageAfterArmour = context.Damage.RawDamage;
            return;
        }

        // Collect armour coverages from the target's body parts' worn items
        var coverages = CollectArmourCoverages(context);

        var result = _armourResolutionService.Resolve(
            report.HitBodyPart,
            context.Damage.RawDamage,
            context.Damage.StrikeIntensity,
            context.Damage.WeaponSurfaceHardness,
            coverages,
            context.Rng);

        report.DamageAfterArmour = result.DamageAfterArmour;
        report.ArmourBreakEntries.AddRange(result.BreakEntries);
    }

    private static System.Collections.Generic.List<ArmourPartCoverage>? CollectArmourCoverages(PipelineContext context)
    {
        System.Collections.Generic.List<ArmourPartCoverage>? coverages = null;

        foreach (var part in context.Target.BodyParts)
        {
            foreach (var worn in part.WornItems)
            {
                // ArmourPartCoverage would come from the item's armour data.
                // For now, the pipeline step collects what's available.
                // The full item lookup is wired in Phase 9 when ContainerService exists.
            }
        }

        return coverages;
    }
}
