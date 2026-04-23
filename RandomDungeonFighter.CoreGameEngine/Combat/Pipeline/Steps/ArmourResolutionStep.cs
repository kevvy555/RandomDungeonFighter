using RandomDungeonFighter.CoreGameEngine.Items.Common;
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

        // Collect armour layers from the target's body parts' worn items
        var layers = CollectArmourLayers(context, report.HitBodyPart);

        var result = _armourResolutionService.Resolve(
            report.HitBodyPart,
            context.Damage.RawDamage,
            context.Damage.StrikeIntensity,
            context.Damage.WeaponSurfaceHardness,
            layers,
            context.Rng);

        report.DamageAfterArmour = result.DamageAfterArmour;
        report.ArmourDurabilityDeltas.AddRange(result.DurabilityDeltas);
        report.ArmourBreakEntries.AddRange(result.BreakEntries);
    }

    /// <summary>
    /// Collects all armour layers from items worn on the hit body part. Looks up each worn
    /// item in <see cref="PipelineContext.ItemStorage"/> and wraps coverages with owning item id
    /// and part material for break reporting.
    /// </summary>
    private static System.Collections.Generic.List<ArmourWornLayer>? CollectArmourLayers(
        PipelineContext context,
        Physical.Components.BodyPartComponent hitPart)
    {
        if (context.ItemStorage == null)
            return null;

        System.Collections.Generic.List<ArmourWornLayer>? layers = null;

        // Iterate worn items on the hit body part
        foreach (var worn in hitPart.WornItems)
        {
            var item = context.ItemStorage.GetItem(worn.ItemId);
            if (item?.ArmourCoverage == null)
                continue;

            foreach (var coverage in item.ArmourCoverage)
            {
                if (coverage.BodyPartId != hitPart.ComponentId || coverage.IsDestroyed)
                    continue;

                var materialId = default(DefinitionId);
                if (item.Parts.TryGetValue(coverage.ItemPartId, out var part))
                    materialId = part.MaterialId;

                layers ??= new System.Collections.Generic.List<ArmourWornLayer>();
                layers.Add(new ArmourWornLayer
                {
                    ArmourItemId = item.ItemId,
                    MaterialId = materialId,
                    Coverage = coverage
                });
            }
        }

        return layers;
    }
}
