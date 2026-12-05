
namespace MineIT.WorldGeneration.Terrain.Height;

public readonly record struct BasinHeightContributionResult(
    double TotalDepressionMeters,
    double TotalRimMeters,
    double DominantBasinStrength,
    BasinFeature? DominantBasin,
    bool InDepression,
    bool InRim,
    bool BasinBedSmoothing,
    double DominantDepressionMask);

internal static class BasinHeightContribution
{
    private const double DepressionStrengthThreshold = 0.2d;

    public static BasinHeightContributionResult Evaluate(
        IReadOnlyList<BasinFeature> basins,
        SurfaceFeatureLocalCoordinates local)
    {
        var totalDepression = 0d;
        var totalRim = 0d;
        var dominantStrength = 0d;
        BasinFeature? dominantBasin = null;
        var inDepression = false;
        var inRim = false;
        var basinBedSmoothing = false;

        var dominantDepressionMask = 0d;
        foreach (var basin in basins)
        {
            if (basin.Face != local.Face)
                continue;

            var evaluation = BasinFeatureEvaluator.Evaluate(basin, local.LocalXMeters, local.LocalZMeters);
            if (evaluation.Strength <= 0d)
                continue;

            totalDepression += evaluation.DepressionMeters;
            totalRim += evaluation.RimMeters;

            if (evaluation.Strength > dominantStrength)
            {
                dominantStrength = evaluation.Strength;
                dominantBasin = basin;
                dominantDepressionMask = evaluation.DepressionMask;
            }

            if (evaluation.InDepression)
                inDepression = true;

            if (evaluation.InRim)
                inRim = true;

            if (evaluation.DepressionMeters > (basin.MaxDepthMeters * DepressionStrengthThreshold))
                basinBedSmoothing = true;
        }

        return new BasinHeightContributionResult(
            totalDepression,
            totalRim,
            dominantStrength,
            dominantBasin,
            inDepression,
            inRim,
            basinBedSmoothing,
            dominantDepressionMask);
    }

    public static void ApplyToHeight(
        ref double height,
        BasinHeightContributionResult contribution,
        double proceduralBasinMeters = 0d)
    {
        height -= contribution.TotalDepressionMeters;
        height += contribution.TotalRimMeters;
        if (proceduralBasinMeters > 0d && contribution.DominantDepressionMask > 0d)
        {
            height += proceduralBasinMeters * Math.Clamp(contribution.DominantDepressionMask, 0d, 1d);
        }
    }
}
