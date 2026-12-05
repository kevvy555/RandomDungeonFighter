using MineIT.WorldGeneration.Terrain.Features.Mountains;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

/// <summary>
/// Owns the size tables for boundary-driven valleys and transform features.
/// The convergent mountain tiers in <see cref="MountainRangeTierGeometry"/> are the single
/// baseline; divergent and transform sizes derive from it by fixed scale factors, while
/// transform widths use bespoke caps (cracks stay hair-thin, ridges stay small).
/// </summary>
internal static class BoundaryFeatureTierTables
{
    private const double MetersPerKilometer = 1_000d;

    // Divergent = convergent x 0.70 (30% smaller) across length, width and depth.
    private const double DivergentScale = 0.70d;

    // Transform = convergent x 0.25 (75% smaller) for length and vertical extent;
    // widths are bespoke (see crack/ridge tables below).
    private const double TransformLengthScale = 0.25d;
    private const double TransformVerticalScale = 0.25d;

    // Transform crack widths (km), capped at ~1 km at the largest tier.
    private static readonly (double MinKm, double MaxKm)[] TransformCrackWidthKm =
    {
        (0.05d, 0.20d),
        (0.10d, 0.40d),
        (0.20d, 0.60d),
        (0.40d, 0.80d),
        (0.60d, 1.00d),
    };

    // Transform ridge widths (km), capped at ~20 km at the largest tier.
    private static readonly (double MinKm, double MaxKm)[] TransformRidgeWidthKm =
    {
        (1d, 4d),
        (2d, 7d),
        (4d, 11d),
        (7d, 15d),
        (11d, 20d),
    };

    public static MountainRangeTier RollTier(double boundaryStress, ref int rng)
    {
        if (boundaryStress >= 0.8d && SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.15d)
            return MountainRangeTier.MegaBelt;

        var roll = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng);
        if (roll < 0.35d)
            return MountainRangeTier.MountainCluster;
        if (roll < 0.65d)
            return MountainRangeTier.SmallRange;
        if (roll < 0.85d)
            return MountainRangeTier.MountainProvince;
        if (roll < 0.96d)
            return MountainRangeTier.LargeRange;
        return MountainRangeTier.MegaBelt;
    }

    public static (double LengthMeters, double TroughWidthMeters, double DepthMeters) SampleDivergentValley(
        MountainRangeTier tier,
        double planetRadiusMeters,
        ref int rng)
    {
        var spec = MountainRangeTierGeometry.GetSpec(tier);
        var length = SampleScaledLength(spec, DivergentScale, planetRadiusMeters, ref rng);
        var width = SampleScaledWidth(spec, DivergentScale, planetRadiusMeters, ref rng);
        var depth = SampleScaledVertical(spec, DivergentScale, ref rng);
        return (length, width, depth);
    }

    public static (double LengthMeters, double TroughWidthMeters, double DepthMeters) SampleTransformCrack(
        MountainRangeTier tier,
        double planetRadiusMeters,
        ref int rng)
    {
        var spec = MountainRangeTierGeometry.GetSpec(tier);
        var length = SampleScaledLength(spec, TransformLengthScale, planetRadiusMeters, ref rng);
        var width = SampleBespokeWidth(TransformCrackWidthKm[(int)tier], planetRadiusMeters, ref rng);
        var depth = SampleScaledVertical(spec, TransformVerticalScale, ref rng);
        return (length, width, depth);
    }

    public static (double LengthMeters, double CoreWidthMeters, double HeightMeters) SampleTransformRidge(
        MountainRangeTier tier,
        double planetRadiusMeters,
        ref int rng)
    {
        var spec = MountainRangeTierGeometry.GetSpec(tier);
        var length = SampleScaledLength(spec, TransformLengthScale, planetRadiusMeters, ref rng);
        var width = SampleBespokeWidth(TransformRidgeWidthKm[(int)tier], planetRadiusMeters, ref rng);
        var height = SampleScaledVertical(spec, TransformVerticalScale, ref rng);
        return (length, width, height);
    }

    private static double SampleScaledLength(
        MountainRangeTierGeometry.TierSpec spec,
        double scale,
        double planetRadiusMeters,
        ref int rng)
    {
        var length = MountainRangeFeatureFactory.Lerp(
            spec.LengthMinKm * MetersPerKilometer,
            spec.LengthMaxKm * MetersPerKilometer,
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)) * scale;
        return MountainRangeFeatureMetrics.ClampLengthToPlanet(length, planetRadiusMeters);
    }

    private static double SampleScaledWidth(
        MountainRangeTierGeometry.TierSpec spec,
        double scale,
        double planetRadiusMeters,
        ref int rng)
    {
        var width = MountainRangeFeatureFactory.Lerp(
            spec.WidthMinKm * MetersPerKilometer,
            spec.WidthMaxKm * MetersPerKilometer,
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)) * scale;
        return MountainRangeFeatureMetrics.ClampWidthToPlanet(width, planetRadiusMeters);
    }

    private static double SampleBespokeWidth(
        (double MinKm, double MaxKm) widthKm,
        double planetRadiusMeters,
        ref int rng)
    {
        var width = MountainRangeFeatureFactory.Lerp(
            widthKm.MinKm * MetersPerKilometer,
            widthKm.MaxKm * MetersPerKilometer,
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        return MountainRangeFeatureMetrics.ClampWidthToPlanet(width, planetRadiusMeters);
    }

    private static double SampleScaledVertical(
        MountainRangeTierGeometry.TierSpec spec,
        double scale,
        ref int rng)
    {
        return MountainRangeFeatureFactory.Lerp(
            spec.HeightMinMeters,
            spec.HeightMaxMeters,
            SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)) * scale;
    }
}
