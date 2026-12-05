using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Height;

internal readonly record struct FeatureRiftContribution(double DepressionMeters);

internal static class RiftValleyHeightContribution
{
    public static FeatureRiftContribution Evaluate(
        PlanetDefinition planet,
        IRiftValleyFeatureProvider rifts,
        SurfaceSampleRequest request,
        Vector3D unitDirection)
    {
        var nearby = rifts.GetNearbyRiftValleys(request);
        if (nearby.Count == 0)
            return new FeatureRiftContribution(0d);

        var best = 0d;
        foreach (var feature in nearby)
        {
            var contribution = RiftValleyEvaluator.Evaluate(planet, unitDirection, feature);
            if (contribution.DepressionMeters > best)
                best = contribution.DepressionMeters;
        }

        return new FeatureRiftContribution(best);
    }
}
