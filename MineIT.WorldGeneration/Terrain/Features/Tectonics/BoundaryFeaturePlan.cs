using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Terrain.Features.Mountains;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

internal enum BoundaryFeatureSlotKind
{
    Valley,
    Crack,
    Ridge,
}

internal readonly record struct BoundaryFeatureSlot(
    BoundaryFeatureSlotKind Kind,
    double CursorMeters,
    double LengthMeters,
    double WidthMeters,
    double VerticalMeters,
    MountainRangeTier Tier);

/// <summary>
/// Deterministic placement walk for divergent and transform boundary features.
/// Divergent arcs yield valley slots; transform arcs yield grouped, homogeneous
/// crack or ridge slots (50/50 per slot). Both generators rebuild the same plan
/// (pure function of planet seed + arc) and filter to the slot kinds they own,
/// so cracks (rifts) and ridges (mountains) never overlap.
///
/// Placement is continuous (mirroring the convergent guaranteed path) so long
/// boundaries are covered end-to-end, with only random post-placement gaps
/// between features rather than long featureless stretches.
/// </summary>
internal static class BoundaryFeaturePlan
{
    // Random gap inserted after each placed feature so coverage is dense but not
    // literally continuous. Mirrors the convergent mountain generator.
    private const double PostPlacementMinimumGapMeters = 27_000d;
    private const double PostPlacementMaximumGapMeters = 100_000d;

    private const double DivergentMinimumFeatureLengthMeters = 30_000d;
    private const double TransformMinimumFeatureLengthMeters = 4_000d;

    public static IReadOnlyList<BoundaryFeatureSlot> BuildDivergent(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc) =>
        Build(planet, arc, transform: false);

    public static IReadOnlyList<BoundaryFeatureSlot> BuildTransform(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc) =>
        Build(planet, arc, transform: true);

    private static IReadOnlyList<BoundaryFeatureSlot> Build(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc,
        bool transform)
    {
        var minFeatureLength = transform
            ? TransformMinimumFeatureLengthMeters
            : DivergentMinimumFeatureLengthMeters;
        if (arc.ArcLengthMeters < minFeatureLength)
            return Array.Empty<BoundaryFeatureSlot>();

        var slots = new List<BoundaryFeatureSlot>();
        var rng = SeedDerivation.DeriveSubSeed(
            planet.Terrain.Seed,
            $"boundary-feature-plan-{(transform ? "t" : "d")}-{arc.ArcId}");
        var cursorMeters = 0d;

        while (cursorMeters + minFeatureLength < arc.ArcLengthMeters)
        {
            var slot = CreateSlot(planet, arc, transform, cursorMeters, minFeatureLength, ref rng);
            if (slot is null)
                break;

            slots.Add(slot.Value);
            cursorMeters += slot.Value.LengthMeters + MountainRangeFeatureFactory.Lerp(
                PostPlacementMinimumGapMeters,
                PostPlacementMaximumGapMeters,
                SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        }

        return slots;
    }

    private static BoundaryFeatureSlot? CreateSlot(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc,
        bool transform,
        double cursorMeters,
        double minFeatureLength,
        ref int rng)
    {
        var tier = BoundaryFeatureTierTables.RollTier(arc.BoundaryStress, ref rng);
        BoundaryFeatureSlotKind kind;
        double lengthMeters;
        double widthMeters;
        double verticalMeters;

        if (!transform)
        {
            (lengthMeters, widthMeters, verticalMeters) = BoundaryFeatureTierTables.SampleDivergentValley(
                tier,
                planet.RadiusMeters,
                ref rng);
            kind = BoundaryFeatureSlotKind.Valley;
        }
        else if (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.5d)
        {
            (lengthMeters, widthMeters, verticalMeters) = BoundaryFeatureTierTables.SampleTransformCrack(
                tier,
                planet.RadiusMeters,
                ref rng);
            kind = BoundaryFeatureSlotKind.Crack;
        }
        else
        {
            (lengthMeters, widthMeters, verticalMeters) = BoundaryFeatureTierTables.SampleTransformRidge(
                tier,
                planet.RadiusMeters,
                ref rng);
            kind = BoundaryFeatureSlotKind.Ridge;
        }

        var remainingMeters = arc.ArcLengthMeters - cursorMeters;
        if (remainingMeters < minFeatureLength)
            return null;

        // Floor the placed length to the minimum so small tiers still yield a usable
        // feature (and keep the walk advancing) rather than aborting placement.
        var featureLengthMeters = Math.Min(Math.Max(lengthMeters, minFeatureLength), remainingMeters);

        return new BoundaryFeatureSlot(kind, cursorMeters, featureLengthMeters, widthMeters, verticalMeters, tier);
    }
}
