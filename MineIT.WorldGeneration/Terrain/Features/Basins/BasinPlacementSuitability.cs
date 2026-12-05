using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Terrain.Features.Basins;

internal static class BasinPlacementSuitability
{
    private const int RingSampleCount = 8;
    private const double RingRadiusFraction = 0.72d;
    private const double SlopeSampleSpacingMeters = 48d;
    private const double FillSpillToleranceMeters = 1.5d;

    public static SurfaceBiomeCalibratedThresholds ResolvePlacementThresholds(PlanetDefinition planet) =>
        planet.CalibratedBiomeThresholds
        ?? SurfaceBiomeCalibratedThresholds.FromProfileDefaults(planet.Terrain.Profile) with
        {
            ForestAffinityThreshold = ArchetypeBiomeParameters.ResolveForestAffinityThreshold(planet),
            WetlandMoistureThreshold = ArchetypeBiomeParameters.ResolveWetlandMoistureThreshold(planet),
        };

    public static bool RequiresDryLandBasinPlacement(PlanetDefinition planet) =>
        PlanetTypeGameplayMapping.IsWaterWorldBranch(planet.PlanetType)
        || planet.ArchetypeAttributes.Hydrology.WaterPresence * 100f > 85f
        || planet.Terrain.Profile.SeaLevelMeters >= TerrainTuning.HighSeaLevelBasinPlacementThresholdMeters;

    public static bool IsOnDryLand(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature candidate) =>
        IsOnDryLandAt(planet, ToCenterLocal(candidate), mountainRanges);

    public static bool IsOnDryLandAt(
        PlanetDefinition planet,
        SurfaceFeatureLocalCoordinates local,
        IMountainRangeFeatureProvider? mountainRanges = null)
    {
        if (!RequiresDryLandBasinPlacement(planet))
            return true;

        if (mountainRanges is null)
        {
            var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
            var unitDirection = CubeSphereProjection.ToUnitSphere(address);
            var macroHeight = TerrainHeightEvaluation.EvaluateMacroPlacementHeightMeters(planet, unitDirection);
            var minimumHeight = planet.Terrain.Profile.SeaLevelMeters + TerrainTuning.MinBasinCenterDryClearanceMeters;
            return macroHeight >= minimumHeight;
        }

        var placementField = new TerrainFeaturePlacementField(planet, mountainRanges);
        return placementField.IsDryLandFeatureAllowedAt(local);
    }

    public static bool IsSuitableBasinSite(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceBiomeCalibratedThresholds biomeThresholds,
        BasinFeature candidate)
    {
        return candidate.Kind switch
        {
            BasinFeatureKind.Volcanic => IsSuitableVolcanicBasinSite(planet, mountainRanges, candidate),
            _ => IsSuitableLowlandLakeBasinSite(planet, mountainRanges, biomeThresholds, candidate),
        };
    }

    public static bool CanRetainStandingWater(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin,
        double fillLevelMeters)
    {
        if (basin.Kind == BasinFeatureKind.Volcanic)
            return CanRetainVolcanicLiquid(planet, mountainRanges, basin, fillLevelMeters);

        foreach (var ringLocal in SampleBasinRingLocals(basin))
        {
            var rimHeight = SamplePostBasinHeight(planet, mountainRanges, basin, ringLocal);
            if (rimHeight < fillLevelMeters - FillSpillToleranceMeters)
                return false;
        }

        return true;
    }

    internal static List<double> SampleBasinRimHeights(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin)
    {
        var rimHeights = new List<double>(RingSampleCount);
        foreach (var ringLocal in SampleBasinRingLocals(basin))
            rimHeights.Add(SamplePostBasinHeight(planet, mountainRanges, basin, ringLocal));

        return rimHeights;
    }

    private static bool CanRetainVolcanicLiquid(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin,
        double fillLevelMeters)
    {
        if (SurfaceWaterClassifier.ComputeVolcanicLiquidFactor(planet) < 0.35d)
            return false;

        foreach (var ringLocal in SampleBasinRingLocals(basin))
        {
            var rimHeight = SamplePostBasinHeight(planet, mountainRanges, basin, ringLocal);
            if (rimHeight < fillLevelMeters - FillSpillToleranceMeters)
                return false;
        }

        return true;
    }

    public static bool IsEligibleLowlandLakeBasin(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin,
        double fillLevelMeters)
    {
        if (basin.Kind is BasinFeatureKind.Volcanic)
            return false;

        return CanRetainStandingWater(planet, mountainRanges, basin, fillLevelMeters)
            && HasAcceptablyFlatLakeBed(planet, mountainRanges, basin);
    }

    private static bool IsSuitableLowlandLakeBasinSite(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceBiomeCalibratedThresholds biomeThresholds,
        BasinFeature candidate)
    {
        var centerLocal = ToCenterLocal(candidate);
        var centerPreHeight = SamplePreFeatureHeight(planet, mountainRanges, centerLocal);
        var centerNoise = EvaluatePreFeatureNoise(planet, centerLocal);

        if (planet.TectonicLayout.PlateCount >= 2)
        {
            var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(centerLocal, planet.RadiusMeters);
            var unitDirection = CubeSphereProjection.ToUnitSphere(address);
            var boundary = planet.TectonicLayout.SampleBoundary(unitDirection, planet.RadiusMeters);
            if (boundary.DistanceToBoundaryMeters <= ResolveBasinLowlandBoundaryDistanceMeters(planet))
                return false;
        }
        else if (centerNoise.MountainMask > TerrainTuning.MaxLowlandBasinMountainMask)
        {
            return false;
        }

        if (EstimatePreFeatureSlope(planet, mountainRanges, centerLocal) > TerrainTuning.MaxLowlandBasinPlacementSlope)
            return false;

        var ringHeights = SampleRingPreFeatureHeights(planet, mountainRanges, candidate);
        if (ringHeights.Count == 0)
            return false;

        if (ringHeights.Min() < centerPreHeight - TerrainTuning.MaxBasinDownhillDropMeters)
            return false;

        return true;
    }

    private static bool IsSuitableVolcanicBasinSite(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature candidate)
    {
        var centerLocal = ToCenterLocal(candidate);
        return EstimatePreFeatureSlope(planet, mountainRanges, centerLocal) <= TerrainTuning.MaxVolcanicBasinPlacementSlope;
    }

    private static SurfaceFeatureLocalCoordinates ToCenterLocal(BasinFeature candidate) =>
        new(candidate.Face, candidate.CenterLocalXMeters, candidate.CenterLocalZMeters);

    public static bool HasAcceptablyFlatLakeBed(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin)
    {
        var bedHeights = SamplePreFeatureBedHeights(planet, mountainRanges, basin);
        if (bedHeights.Count < 3)
            return false;

        if (bedHeights.Max() - bedHeights.Min() > TerrainTuning.MaxLakeBedReliefMeters)
            return false;

        return EstimateBedSlope(basin, bedHeights) <= TerrainTuning.MaxLakeBedSlope;
    }

    private static List<double> SamplePreFeatureBedHeights(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin)
    {
        var heights = new List<double>(5);
        foreach (var local in SampleDepressionBedLocals(basin))
            heights.Add(SamplePreFeatureHeight(planet, mountainRanges, local));

        return heights;
    }

    private static IEnumerable<SurfaceFeatureLocalCoordinates> SampleDepressionBedLocals(BasinFeature basin)
    {
        const double bedSampleRadiusFraction = 0.38d;
        yield return ToCenterLocal(basin);

        var cos = Math.Cos(basin.RotationRadians);
        var sin = Math.Sin(basin.RotationRadians);
        var radiusX = basin.MajorRadiusMeters * bedSampleRadiusFraction;
        var radiusZ = basin.MinorRadiusMeters * bedSampleRadiusFraction;

        foreach (var (axisX, axisZ) in new (double X, double Z)[]
                 {
                     (radiusX, 0d),
                     (-radiusX, 0d),
                     (0d, radiusZ),
                     (0d, -radiusZ),
                 })
        {
            var offsetX = (axisX * cos) - (axisZ * sin);
            var offsetZ = (axisX * sin) + (axisZ * cos);
            yield return new SurfaceFeatureLocalCoordinates(
                basin.Face,
                basin.CenterLocalXMeters + offsetX,
                basin.CenterLocalZMeters + offsetZ);
        }
    }

    private static double EstimateBedSlope(BasinFeature basin, IReadOnlyList<double> bedHeights)
    {
        if (bedHeights.Count < 2)
            return double.PositiveInfinity;

        var spacing = basin.MajorRadiusMeters * 0.38d;
        var centerHeight = bedHeights[0];
        var maxSlope = 0d;
        for (var i = 1; i < bedHeights.Count; i++)
            maxSlope = Math.Max(maxSlope, Math.Abs(bedHeights[i] - centerHeight) / spacing);

        return maxSlope;
    }

    private static IEnumerable<SurfaceFeatureLocalCoordinates> SampleBasinRingLocals(BasinFeature basin)
    {
        var cos = Math.Cos(basin.RotationRadians);
        var sin = Math.Sin(basin.RotationRadians);

        for (var i = 0; i < RingSampleCount; i++)
        {
            var angle = (Math.PI * 2d * i) / RingSampleCount;
            var axisX = Math.Cos(angle) * basin.MajorRadiusMeters * RingRadiusFraction;
            var axisZ = Math.Sin(angle) * basin.MinorRadiusMeters * RingRadiusFraction;
            var offsetX = (axisX * cos) - (axisZ * sin);
            var offsetZ = (axisX * sin) + (axisZ * cos);
            yield return new SurfaceFeatureLocalCoordinates(
                basin.Face,
                basin.CenterLocalXMeters + offsetX,
                basin.CenterLocalZMeters + offsetZ);
        }
    }

    private static List<double> SampleRingPreFeatureHeights(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin)
    {
        var heights = new List<double>(RingSampleCount);
        foreach (var ringLocal in SampleBasinRingLocals(basin))
            heights.Add(SamplePreFeatureHeight(planet, mountainRanges, ringLocal));

        return heights;
    }

    private static double SamplePreFeatureHeight(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local)
    {
        var noise = EvaluatePreFeatureNoise(planet, local);
        return noise.HeightMeters + EvaluateFeatureMountainMeters(planet, mountainRanges, local);
    }

    private static double SamplePostBasinHeight(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        BasinFeature basin,
        SurfaceFeatureLocalCoordinates local)
    {
        var height = SamplePreFeatureHeight(planet, mountainRanges, local);
        var evaluation = BasinFeatureEvaluator.Evaluate(basin, local.LocalXMeters, local.LocalZMeters);
        height -= evaluation.DepressionMeters;
        height += evaluation.RimMeters;
        return height;
    }

    private static TerrainNoiseLayerEvaluation EvaluatePreFeatureNoise(
        PlanetDefinition planet,
        SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateNoiseLayers(planet, unitDirection);
    }

    private static double EvaluateFeatureMountainMeters(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters);
        var request = new SurfaceSampleRequest(planet.PlanetId, address);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        return TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
            planet,
            mountainRanges,
            request,
            unitDirection,
            local).Meters;
    }

    private static double EstimatePreFeatureSlope(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceFeatureLocalCoordinates local)
    {
        var spacing = SlopeSampleSpacingMeters;
        var east = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, spacing, 0d));
        var west = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, -spacing, 0d));
        var north = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, 0d, spacing));
        var south = SamplePreFeatureHeight(planet, mountainRanges, OffsetLocal(local, 0d, -spacing));

        var dhdx = (east - west) / (2d * spacing);
        var dhdz = (north - south) / (2d * spacing);
        return Math.Sqrt((dhdx * dhdx) + (dhdz * dhdz));
    }

    private static SurfaceFeatureLocalCoordinates OffsetLocal(
        SurfaceFeatureLocalCoordinates local,
        double eastMeters,
        double northMeters) =>
        new(local.Face, local.LocalXMeters + eastMeters, local.LocalZMeters + northMeters);

    private static double ResolveBasinLowlandBoundaryDistanceMeters(PlanetDefinition planet) =>
        planet.Terrain.Profile.MountainFeatureRegionSizeMeters * 0.35d;
}
