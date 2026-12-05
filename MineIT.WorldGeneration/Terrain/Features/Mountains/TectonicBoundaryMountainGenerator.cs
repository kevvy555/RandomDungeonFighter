using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Mountains;

internal static class TectonicBoundaryMountainGenerator
{
    // Tuned for ~50% denser boundary ranges vs the original 80–200 km skip band and full tier slice length.
    private const double MinimumGapMeters = 53_000d;
    private const double MaximumGapMeters = 133_000d;
    private const double PostPlacementMinimumGapMeters = 27_000d;
    private const double PostPlacementMaximumGapMeters = 100_000d;
    private const double MinimumFeatureLengthMeters = 40_000d;
    private const double ArcSliceLengthScale = 2d / 3d;

    public static IReadOnlyList<MountainRangeFeature> Build(PlanetDefinition planet)
    {
        var layout = planet.TectonicLayout;
        if (layout.BoundaryArcs.Count == 0 && layout.Hotspots.Count == 0)
            return Array.Empty<MountainRangeFeature>();

        var profile = planet.Terrain.Profile;
        var parameters = MountainRangeArchetypeParameters.Get(planet);
        var features = new List<MountainRangeFeature>();

        foreach (var arc in layout.BoundaryArcs)
        {
            if (arc.Kinematics != PlateBoundaryKinematics.Convergent)
                continue;

            if (arc.SuppressLandSpines)
                continue;

            features.AddRange(PlaceRangesAlongArc(planet, profile, parameters, arc));
        }

        foreach (var arc in layout.BoundaryArcs)
        {
            if (arc.Kinematics != PlateBoundaryKinematics.Transform)
                continue;

            foreach (var slot in BoundaryFeaturePlan.BuildTransform(planet, arc))
            {
                if (slot.Kind != BoundaryFeatureSlotKind.Ridge)
                    continue;

                var ridge = CreateTransformRidgeFeature(planet, profile, parameters, arc, slot);
                if (ridge is not null)
                    features.Add(ridge);
            }
        }

        foreach (var hotspot in layout.Hotspots)
            features.Add(CreateHotspotFeature(planet, profile, parameters, hotspot));

        return features;
    }

    private static MountainRangeFeature? CreateTransformRidgeFeature(
        PlanetDefinition planet,
        PlanetTerrainProfile profile,
        ArchetypeMountainParameters parameters,
        TectonicPlateBoundaryArc arc,
        BoundaryFeatureSlot slot)
    {
        var spineDirections = TectonicBoundaryArcSampler.SliceArc(
            arc.EdgeDirections,
            slot.CursorMeters,
            slot.LengthMeters,
            planet.RadiusMeters,
            parameters);
        if (spineDirections.Count < 2)
            return null;

        var anchorDirection = spineDirections[spineDirections.Count / 2].Normalize();
        var seedAddress = CubeSphereProjection.FromUnitSphere(anchorDirection, planet.RadiusMeters);
        var seedLocal = SurfaceFeatureLocalCoordinatesConverter.FromAddress(seedAddress, planet.RadiusMeters);
        var spinePoints = new List<SurfaceFeaturePoint>(spineDirections.Count);
        foreach (var direction in spineDirections)
        {
            spinePoints.Add(MountainRangeSphericalGeometry.ProjectDirectionToLocalPlane(
                direction,
                seedLocal,
                planet.RadiusMeters));
        }

        var rng = SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"transform-ridge-{arc.ArcId}-{slot.CursorMeters:F0}");
        var heightJitter = MountainRangeFeatureFactory.Lerp(0.8d, 1.15d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var falloffPower = MountainRangeFeatureFactory.Lerp(parameters.FalloffPowerMin, parameters.FalloffPowerMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var peakDensity = MountainRangeFeatureFactory.Lerp(parameters.PeakDensityMin, parameters.PeakDensityMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var foothillScale = MountainRangeFeatureFactory.Lerp(parameters.FoothillWidthScaleMin, parameters.FoothillWidthScaleMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));

        return new MountainRangeFeature(
            FeatureId: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"transform-ridge-{arc.ArcId}-{slot.CursorMeters:F0}"),
            Face: seedLocal.Face,
            SpinePoints: spinePoints,
            SpineUnitDirections: spineDirections,
            Spurs: Array.Empty<MountainRangeSpur>(),
            Passes: Array.Empty<MountainRangePass>(),
            CoreWidthMeters: slot.WidthMeters,
            FoothillWidthMeters: slot.WidthMeters * foothillScale,
            MaxHeightMeters: slot.VerticalMeters * heightJitter,
            Tier: slot.Tier,
            FalloffPower: falloffPower,
            RidgeSharpness: profile.MountainSharpness,
            PeakDensity: peakDensity,
            Seed: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"transform-ridge-{arc.ArcId}"),
            SourceKind: MountainRangeSourceKind.TransformRidge);
    }

    private static IEnumerable<MountainRangeFeature> PlaceRangesAlongArc(
        PlanetDefinition planet,
        PlanetTerrainProfile profile,
        ArchetypeMountainParameters parameters,
        TectonicPlateBoundaryArc arc)
    {
        var multipliers = MountainFormationMultipliers.Get(arc.FormationType);
        var rng = SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"boundary-arc-{arc.ArcId}");
        var cursorMeters = 0d;

        while (cursorMeters + MinimumFeatureLengthMeters < arc.ArcLengthMeters)
        {
            if (ShouldSkipGap(planet, arc, cursorMeters, ref rng))
            {
                cursorMeters += MountainRangeFeatureFactory.Lerp(
                    MinimumGapMeters,
                    MaximumGapMeters,
                    SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                continue;
            }

            if (!ShouldPlaceBoundaryRange(planet, arc, ref rng))
            {
                cursorMeters += MountainRangeFeatureFactory.Lerp(
                    MinimumGapMeters,
                    MaximumGapMeters,
                    SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
                continue;
            }

            var tier = MountainRangeFeatureFactory.RollBoundaryTier(arc.FormationType, arc.BoundaryStress, ref rng);
            var geometry = MountainRangeFeatureFactory.ResolveTierGeometry(
                tier,
                planet.RadiusMeters,
                profile.MountainAmplitudeMeters,
                ref rng);
            var featureLengthMeters = Math.Min(
                geometry.TotalLengthMeters
                    * MountainRangeFeatureFactory.Lerp(0.8d, 1.2d, arc.BoundaryStress)
                    * multipliers.HeightMultiplier
                    * ArcSliceLengthScale,
                arc.ArcLengthMeters - cursorMeters);
            if (featureLengthMeters < MinimumFeatureLengthMeters)
                break;

            var spineDirections = TectonicBoundaryArcSampler.SliceArc(
                arc.EdgeDirections,
                cursorMeters,
                featureLengthMeters,
                planet.RadiusMeters,
                parameters);
            if (spineDirections.Count < 2)
            {
                cursorMeters += featureLengthMeters;
                continue;
            }

            yield return CreateBoundaryFeature(
                planet,
                profile,
                parameters,
                arc,
                tier,
                geometry,
                spineDirections,
                multipliers,
                cursorMeters,
                featureLengthMeters,
                ref rng);

            cursorMeters += featureLengthMeters
                + MountainRangeFeatureFactory.Lerp(
                    PostPlacementMinimumGapMeters,
                    PostPlacementMaximumGapMeters,
                    SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        }
    }

    private static bool ShouldSkipGap(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc,
        double cursorMeters,
        ref int rng)
    {
        if (RequiresGuaranteedMountainRange(arc))
            return false;

        var gapRoll = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"boundary-gap-{arc.ArcId}-{cursorMeters:F0}"));
        var gapThreshold = 1d - (planet.Terrain.Profile.MountainRangeFrequency * arc.BoundaryStress * 0.35d);
        return gapRoll < gapThreshold;
    }

    private static bool ShouldPlaceBoundaryRange(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc,
        ref int rng)
    {
        if (RequiresGuaranteedMountainRange(arc))
            return true;

        var multipliers = MountainFormationMultipliers.Get(arc.FormationType);
        var placementRoll = SurfaceFeatureRegionGrid.NextUnitRandom(ref rng);
        var threshold = planet.Terrain.Profile.MountainRangeFrequency
            * arc.BoundaryStress
            * multipliers.PlacementWeight;
        return placementRoll < threshold;
    }

    private static bool RequiresGuaranteedMountainRange(TectonicPlateBoundaryArc arc) =>
        arc.Kinematics == PlateBoundaryKinematics.Convergent
        && arc.FormationType is MountainFormationType.ContinentalCollision
            or MountainFormationType.VolcanicArc
            or MountainFormationType.IslandArc
            or MountainFormationType.FoldThrustBelt;

    private static MountainRangeFeature CreateBoundaryFeature(
        PlanetDefinition planet,
        PlanetTerrainProfile profile,
        ArchetypeMountainParameters parameters,
        TectonicPlateBoundaryArc arc,
        MountainRangeTier tier,
        MountainRangeFeatureFactory.TierGeometry geometry,
        IReadOnlyList<Vector3D> spineDirections,
        MountainFormationMultipliers.FormationMultipliers multipliers,
        double cursorMeters,
        double featureLengthMeters,
        ref int rng)
    {
        var anchorDirection = spineDirections[spineDirections.Count / 2].Normalize();
        var seedAddress = CubeSphereProjection.FromUnitSphere(anchorDirection, planet.RadiusMeters);
        var seedLocal = SurfaceFeatureLocalCoordinatesConverter.FromAddress(seedAddress, planet.RadiusMeters);
        var spinePoints = new List<SurfaceFeaturePoint>(spineDirections.Count);
        foreach (var direction in spineDirections)
        {
            spinePoints.Add(MountainRangeSphericalGeometry.ProjectDirectionToLocalPlane(
                direction,
                seedLocal,
                planet.RadiusMeters));
        }

        var heightJitter = MountainRangeFeatureFactory.Lerp(0.72d, 1.38d, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var arcCenterMeters = cursorMeters + (featureLengthMeters * 0.5d);
        var arcCenter01 = arcCenterMeters / Math.Max(arc.ArcLengthMeters, 1d);
        var arcEnvelope = Math.Sin(arcCenter01 * Math.PI);
        var maxHeight = geometry.MaxHeightMeters
            * heightJitter
            * MountainRangeFeatureFactory.Lerp(0.7d, 1.1d, arc.BoundaryStress)
            * multipliers.HeightMultiplier
            * (0.4d + (0.6d * arcEnvelope));
        var ridgeSharpness = profile.MountainSharpness * multipliers.RidgeSharpnessMultiplier;
        var falloffPower = MountainRangeFeatureFactory.Lerp(parameters.FalloffPowerMin, parameters.FalloffPowerMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var peakDensity = MountainRangeFeatureFactory.Lerp(parameters.PeakDensityMin, parameters.PeakDensityMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var foothillScale = MountainRangeFeatureFactory.Lerp(parameters.FoothillWidthScaleMin, parameters.FoothillWidthScaleMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var spurs = MountainRangeFeatureFactory.BuildSpurs(spinePoints, geometry.SpurCount, geometry.CoreWidthMeters, ref rng);
        var passes = MountainRangeFeatureFactory.BuildPasses(geometry.PassCount, geometry.CoreWidthMeters, ref rng);

        return new MountainRangeFeature(
            FeatureId: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"boundary-mountain-{arc.ArcId}-{cursorMeters:F0}"),
            Face: seedLocal.Face,
            SpinePoints: spinePoints,
            SpineUnitDirections: spineDirections,
            Spurs: spurs,
            Passes: passes,
            CoreWidthMeters: geometry.CoreWidthMeters,
            FoothillWidthMeters: geometry.CoreWidthMeters * foothillScale,
            MaxHeightMeters: maxHeight,
            Tier: tier,
            FalloffPower: falloffPower,
            RidgeSharpness: ridgeSharpness,
            PeakDensity: peakDensity,
            Seed: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"boundary-mountain-{arc.ArcId}"),
            SourceKind: MountainRangeSourceKind.Boundary);
    }

    private static MountainRangeFeature CreateHotspotFeature(
        PlanetDefinition planet,
        PlanetTerrainProfile profile,
        ArchetypeMountainParameters parameters,
        TectonicHotspotCell hotspot)
    {
        var multipliers = MountainFormationMultipliers.Get(MountainFormationType.HotspotDome);
        var address = CubeSphereProjection.FromUnitSphere(hotspot.Direction, planet.RadiusMeters);
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planet.RadiusMeters);

        var rng = SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"hotspot-mountain-{hotspot.HotspotId}");
        var tier = MountainRangeTier.SmallRange;
        var geometry = MountainRangeFeatureFactory.ResolveTierGeometry(
            tier,
            planet.RadiusMeters,
            profile.MountainAmplitudeMeters,
            ref rng);
        var spineLength = geometry.TotalLengthMeters * 0.55d * multipliers.HeightMultiplier;
        var spinePoints = MountainRangeFeatureFactory.BuildCenteredSpine(
            local.LocalXMeters,
            local.LocalZMeters,
            heading: 0d,
            spineLength,
            geometry.SegmentCount,
            parameters,
            ref rng);

        var maxHeight = geometry.MaxHeightMeters
            * 0.45d
            * hotspot.UpliftStress
            * multipliers.HeightMultiplier;
        var foothillScale = MountainRangeFeatureFactory.Lerp(parameters.FoothillWidthScaleMin, parameters.FoothillWidthScaleMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng));
        var spurs = MountainRangeFeatureFactory.BuildSpurs(spinePoints, geometry.SpurCount, geometry.CoreWidthMeters, ref rng);
        var passes = MountainRangeFeatureFactory.BuildPasses(geometry.PassCount, geometry.CoreWidthMeters, ref rng);

        return new MountainRangeFeature(
            FeatureId: unchecked((long)hotspot.HotspotId << 40) | (uint)planet.Terrain.Seed,
            Face: local.Face,
            SpinePoints: spinePoints,
            SpineUnitDirections: Array.Empty<Vector3D>(),
            Spurs: spurs,
            Passes: passes,
            CoreWidthMeters: geometry.CoreWidthMeters,
            FoothillWidthMeters: geometry.CoreWidthMeters * foothillScale,
            MaxHeightMeters: maxHeight,
            Tier: tier,
            FalloffPower: MountainRangeFeatureFactory.Lerp(parameters.FalloffPowerMin, parameters.FalloffPowerMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)),
            RidgeSharpness: profile.MountainSharpness * multipliers.RidgeSharpnessMultiplier,
            PeakDensity: MountainRangeFeatureFactory.Lerp(parameters.PeakDensityMin, parameters.PeakDensityMax, SurfaceFeatureRegionGrid.NextUnitRandom(ref rng)),
            Seed: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"hotspot-mountain-{hotspot.HotspotId}"),
            SourceKind: MountainRangeSourceKind.Hotspot);
    }
}
