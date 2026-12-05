using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal static class MountainRangeFeatureFactory
{
    private static readonly IReadOnlyList<MountainRangeSpur> EmptySpurs = Array.Empty<MountainRangeSpur>();
    private static readonly IReadOnlyList<MountainRangePass> EmptyPasses = Array.Empty<MountainRangePass>();

    public static MountainRangeTier MapFormationToTier(MountainFormationType formationType) =>
        formationType switch
        {
            MountainFormationType.ContinentalCollision or MountainFormationType.FoldThrustBelt => MountainRangeTier.LargeRange,
            MountainFormationType.VolcanicArc or MountainFormationType.IslandArc => MountainRangeTier.MountainProvince,
            MountainFormationType.HotspotDome => MountainRangeTier.SmallRange,
            MountainFormationType.TransformRidge => MountainRangeTier.MountainCluster,
            MountainFormationType.RiftShoulder => MountainRangeTier.MountainCluster,
            _ => MountainRangeTier.SmallRange,
        };

    public static MountainRangeTier RollTier(ref int rng, ArchetypeMountainParameters parameters)
    {
        var roll = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng);
        var cluster = parameters.MountainClusterTierWeight;
        var small = cluster + parameters.SmallRangeTierWeight;
        var province = small + parameters.MountainProvinceTierWeight;
        var large = province + parameters.LargeRangeTierWeight;
        if (roll < cluster)
            return MountainRangeTier.MountainCluster;
        if (roll < small)
            return MountainRangeTier.SmallRange;
        if (roll < province)
            return MountainRangeTier.MountainProvince;
        if (roll < large)
            return MountainRangeTier.LargeRange;
        return MountainRangeTier.MegaBelt;
    }

    public static MountainRangeTier RollBoundaryTier(
        MountainFormationType formationType,
        double boundaryStress,
        ref int rng)
    {
        var baseTier = MapFormationToTier(formationType);
        if (boundaryStress >= 0.85d
            && baseTier is MountainRangeTier.LargeRange or MountainRangeTier.MountainProvince
            && SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.35d)
            return MountainRangeTier.MegaBelt;

        if (boundaryStress >= 0.65d && baseTier == MountainRangeTier.MountainProvince
            && SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.25d)
            return MountainRangeTier.LargeRange;

        return baseTier;
    }

    public static TierGeometry ResolveTierGeometry(
        MountainRangeTier tier,
        double planetRadiusMeters,
        double amplitudeCeilingMeters,
        ref int rng)
    {
        var (lengthMeters, widthMeters, heightMeters) = MountainRangeTierGeometry.SampleDimensions(
            tier,
            planetRadiusMeters,
            ref rng);
        if (amplitudeCeilingMeters > 0d)
            heightMeters = Math.Min(heightMeters, amplitudeCeilingMeters * 1.5d);

        var segmentCount = MountainRangeTierGeometry.ResolveSegmentCount(lengthMeters);
        var (spurCount, passCount) = MountainRangeTierGeometry.ResolveDetailCounts(tier, ref rng);
        return new TierGeometry(
            heightMeters,
            lengthMeters,
            widthMeters,
            segmentCount,
            spurCount,
            passCount);
    }

    public static IReadOnlyList<SurfaceFeaturePoint> BuildSpine(
        double startX,
        double startZ,
        double heading,
        int segmentCount,
        double stepMeters,
        ArchetypeMountainParameters parameters,
        ref int rng)
    {
        var points = new List<SurfaceFeaturePoint>(segmentCount + 1);
        var x = startX;
        var z = startZ;
        points.Add(new SurfaceFeaturePoint(x, z));

        var dirX = Math.Cos(heading);
        var dirZ = Math.Sin(heading);
        var perpX = -dirZ;
        var perpZ = dirX;
        var curvature = Lerp(parameters.CurvatureAmplitudeMin, parameters.CurvatureAmplitudeMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));

        for (var segment = 1; segment <= segmentCount; segment++)
        {
            var noise = (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2d) - 1d;
            var lateral = noise * curvature * (segment / (double)segmentCount);
            x += (dirX * stepMeters) + (perpX * lateral * 0.35d);
            z += (dirZ * stepMeters) + (perpZ * lateral * 0.35d);
            points.Add(new SurfaceFeaturePoint(x, z));
        }

        return points;
    }

    public static IReadOnlyList<SurfaceFeaturePoint> BuildCenteredSpine(
        double centerX,
        double centerZ,
        double heading,
        double lengthMeters,
        int segmentCount,
        ArchetypeMountainParameters parameters,
        ref int rng)
    {
        var stepMeters = lengthMeters / Math.Max(segmentCount, 1);
        var halfLength = lengthMeters * 0.5d;
        var startX = centerX - (Math.Cos(heading) * halfLength);
        var startZ = centerZ - (Math.Sin(heading) * halfLength);
        return BuildSpine(startX, startZ, heading, segmentCount, stepMeters, parameters, ref rng);
    }

    public static IReadOnlyList<SurfaceFeaturePoint> BuildSpineThroughPoints(
        IReadOnlyList<(double XMeters, double ZMeters)> anchorPoints,
        double targetLengthMeters,
        ArchetypeMountainParameters parameters,
        ref int rng)
    {
        if (anchorPoints.Count == 0)
            return Array.Empty<SurfaceFeaturePoint>();

        if (anchorPoints.Count == 1)
        {
            return new List<SurfaceFeaturePoint>
            {
                new(anchorPoints[0].XMeters, anchorPoints[0].ZMeters),
            };
        }

        var segmentCount = MountainRangeTierGeometry.ResolveSegmentCount(targetLengthMeters);
        var points = new List<SurfaceFeaturePoint>(segmentCount + 1);
        var anchorIndex = 0;
        points.Add(new SurfaceFeaturePoint(anchorPoints[0].XMeters, anchorPoints[0].ZMeters));

        for (var segment = 1; segment <= segmentCount; segment++)
        {
            var t = segment / (double)segmentCount;
            var targetIndex = t * (anchorPoints.Count - 1);
            var lowerIndex = (int)Math.Floor(targetIndex);
            var upperIndex = Math.Min(lowerIndex + 1, anchorPoints.Count - 1);
            var localT = targetIndex - lowerIndex;
            var lower = anchorPoints[lowerIndex];
            var upper = anchorPoints[upperIndex];
            var x = Lerp(lower.XMeters, upper.XMeters, localT);
            var z = Lerp(lower.ZMeters, upper.ZMeters, localT);

            if (anchorIndex + 1 < anchorPoints.Count)
            {
                var heading = Math.Atan2(
                    anchorPoints[anchorIndex + 1].ZMeters - anchorPoints[anchorIndex].ZMeters,
                    anchorPoints[anchorIndex + 1].XMeters - anchorPoints[anchorIndex].XMeters);
                var perpX = -Math.Sin(heading);
                var perpZ = Math.Cos(heading);
                var curvature = Lerp(parameters.CurvatureAmplitudeMin, parameters.CurvatureAmplitudeMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                var noise = (SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * 2d) - 1d;
                var lateral = noise * curvature * 0.02d;
                x += perpX * lateral;
                z += perpZ * lateral;
            }

            points.Add(new SurfaceFeaturePoint(x, z));
            if (targetIndex >= anchorIndex + 1)
                anchorIndex = Math.Min(anchorIndex + 1, anchorPoints.Count - 2);
        }

        return points;
    }

    public static IReadOnlyList<MountainRangeSpur> BuildSpurs(
        IReadOnlyList<SurfaceFeaturePoint> spine,
        int spurCount,
        double coreWidthMeters,
        ref int rng)
    {
        if (spurCount <= 0 || spine.Count < 3)
            return EmptySpurs;

        var spurs = new List<MountainRangeSpur>(spurCount);
        for (var i = 0; i < spurCount; i++)
        {
            var attachIndex = 1 + (int)Math.Floor(SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) * (spine.Count - 2));
            var attach = spine[attachIndex];
            var sign = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng) < 0.5d ? -1d : 1d;
            var angle = sign * Lerp(0.45d, 1.2d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var baseHeading = attachIndex + 1 < spine.Count
                ? Math.Atan2(spine[attachIndex + 1].ZMeters - attach.ZMeters, spine[attachIndex + 1].XMeters - attach.XMeters)
                : Math.Atan2(attach.ZMeters - spine[attachIndex - 1].ZMeters, attach.XMeters - spine[attachIndex - 1].XMeters);
            var spurHeading = baseHeading + angle;
            var spurLength = coreWidthMeters * Lerp(4d, 10d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
            var dirX = Math.Cos(spurHeading);
            var dirZ = Math.Sin(spurHeading);
            var points = new List<SurfaceFeaturePoint>(3)
            {
                attach,
                new(attach.XMeters + (dirX * spurLength * 0.45d), attach.ZMeters + (dirZ * spurLength * 0.45d)),
                new(attach.XMeters + (dirX * spurLength), attach.ZMeters + (dirZ * spurLength)),
            };
            spurs.Add(new MountainRangeSpur(
                points,
                WidthScale: Lerp(0.45d, 0.75d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)),
                HeightScale: Lerp(0.35d, 0.75d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng))));
        }

        return spurs;
    }

    public static IReadOnlyList<MountainRangePass> BuildPasses(int passCount, double coreWidthMeters, ref int rng)
    {
        if (passCount <= 0)
            return EmptyPasses;

        var passes = new List<MountainRangePass>(passCount);
        for (var i = 0; i < passCount; i++)
        {
            passes.Add(new MountainRangePass(
                AxialPosition01: Lerp(0.12d, 0.88d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)),
                WidthMeters: coreWidthMeters * Lerp(0.8d, 1.6d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)),
                DepthFactor: Lerp(0.25d, 0.55d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng))));
        }

        return passes;
    }

    public static double Lerp(double min, double max, double t) => min + ((max - min) * t);

    internal readonly record struct TierGeometry(
        double MaxHeightMeters,
        double TotalLengthMeters,
        double CoreWidthMeters,
        int SegmentCount,
        int SpurCount,
        int PassCount)
    {
        public double StepMeters => TotalLengthMeters / Math.Max(SegmentCount, 1);
    }
}
