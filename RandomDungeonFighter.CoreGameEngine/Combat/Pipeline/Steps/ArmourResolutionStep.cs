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
        var coverages = CollectArmourCoverages(context, report.HitBodyPart);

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

    /// <summary>
    /// Collects all <see cref="ArmourPartCoverage"/> entries from armour items worn on the
    /// hit body part. Looks up each worn item in <see cref="PipelineContext.ItemStorage"/>
    /// and extracts coverages that match the hit body part.
    /// </summary>
    private static System.Collections.Generic.List<ArmourPartCoverage>? CollectArmourCoverages(
        PipelineContext context,
        Physical.Components.BodyPartComponent hitPart)
    {
        if (context.ItemStorage == null)
            return null;

        System.Collections.Generic.List<ArmourPartCoverage>? coverages = null;

        // Iterate worn items on the hit body part
        foreach (var worn in hitPart.WornItems.OrderBy(w=>w.LayerIndex))
        {
            var item = context.ItemStorage.GetItem(worn.ItemId);
            if (item?.ArmourCoverage == null)
                continue;

            foreach (var coverage in item.ArmourCoverage)
            {
                if (coverage.BodyPartId != hitPart.ComponentId || coverage.ItemPartId!=worn.ItemPartId ||
                    !item.Parts.ContainsKey(coverage.ItemPartId) || coverage.IsDestroyed)
                    continue;

                coverages ??= new System.Collections.Generic.List<ArmourPartCoverage>();
                coverages.Add(coverage);
            }
        }

        return coverages;
    }
}
